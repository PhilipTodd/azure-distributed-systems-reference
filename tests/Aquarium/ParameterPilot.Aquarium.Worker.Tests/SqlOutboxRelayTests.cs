using System.Data.Common;
using Azure.Messaging.ServiceBus;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ParameterPilot.Aquarium.Application.Features.Outbox;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using ParameterPilot.Aquarium.Worker;
using Xunit;

namespace ParameterPilot.Aquarium.Worker.Tests;

public sealed class SqlOutboxRelayTests
{
    [LocalSqlFact]
    public async Task DurableRelayFencesWorkersAndRecoversFromOutageAndUnacknowledgedSend()
    {
        var settings = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL"));
        Assert.Matches(@"^(tcp:)?127\.0\.0\.1,[0-9]+$", settings.DataSource);
        Assert.Equal("ReferenceProjectsDb", settings.InitialCatalog);

        var database = $"AquariumOutboxTests_{Guid.NewGuid():N}";
        settings.Pooling = false;
        settings.InitialCatalog = "master";
        await using var server = new SqlConnection(settings.ConnectionString);
        await server.OpenAsync();
        await using (var create = new SqlCommand($"CREATE DATABASE [{database}]", server))
        {
            await create.ExecuteNonQueryAsync();
        }

        try
        {
            settings.InitialCatalog = database;
            await VerifyDatabaseAsync(settings.ConnectionString);
        }
        finally
        {
            // This name is generated above and the test owns the database only after CREATE succeeds.
            await using var drop = new SqlCommand($"DROP DATABASE [{database}]", server);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static async Task VerifyDatabaseAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AquariumDbContext>().UseSqlServer(connectionString,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Aquarium")).Options;
        await using var admin = new AquariumDbContext(options);
        await admin.Database.MigrateAsync();
        await admin.Database.ExecuteSqlRawAsync("""
            CREATE USER [AquariumLocalOutboxWorker] WITHOUT LOGIN;
            GRANT EXECUTE ON [Aquarium].[ClaimOutboxMessage] TO [AquariumLocalOutboxWorker];
            GRANT EXECUTE ON [Aquarium].[FinishOutboxMessage] TO [AquariumLocalOutboxWorker];
            """);

        var services = new ServiceCollection();
        services.AddAquariumOutboxStore(connectionString);
        services.AddDbContext<AquariumDbContext>(options => options.AddInterceptors(new RuntimePrincipal()));
        await using var provider = services.BuildServiceProvider();
        await using var first = provider.CreateAsyncScope();
        await using var second = provider.CreateAsyncScope();
        var firstStore = first.ServiceProvider.GetRequiredService<IAquariumOutboxStore>();
        var secondStore = second.ServiceProvider.GetRequiredService<IAquariumOutboxStore>();
        var sender = new ServiceBusPublisherTests.RecordingSender();
        var publisher = new ServiceBusOutboxPublisher(sender);

        var initial = ServiceBusPublisherTests.CreateLease("TankCreated", Guid.NewGuid(), 1);
        await InsertAsync(admin, initial);
        var claims = await Task.WhenAll(
            firstStore.ClaimAsync(TimeSpan.FromMinutes(2), default),
            secondStore.ClaimAsync(TimeSpan.FromMinutes(2), default));
        var expired = Assert.Single(claims.OfType<OutboxLease>());
        Assert.Equal(initial.Id, expired.Id);
        Assert.Equal(1, expired.AttemptCount);
        Assert.Equal(OutboxPublishStatus.Published, (await publisher.PublishAsync(expired, default)).Status);

        await admin.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [Aquarium].[Outbox] SET [LeaseUntilUtc] = DATEADD(second, -1, SYSUTCDATETIME()) WHERE [Id] = {initial.Id}");
        var replacement = Assert.IsType<OutboxLease>(await secondStore.ClaimAsync(TimeSpan.FromMinutes(2), default));
        Assert.Equal(initial.Id, replacement.Id);
        Assert.Equal(2, replacement.AttemptCount);
        Assert.NotEqual(expired.LeaseId, replacement.LeaseId);
        var published = new OutboxPublishResult(OutboxPublishStatus.Published);
        Assert.False(await firstStore.FinishAsync(expired, published, TimeSpan.Zero, default));
        Assert.Equal(OutboxPublishStatus.Published, (await publisher.PublishAsync(replacement, default)).Status);
        Assert.True(await secondStore.FinishAsync(replacement, published, TimeSpan.Zero, default));
        Assert.Equal(sender.Messages[0].MessageId, sender.Messages[1].MessageId);
        Assert.Null(await firstStore.ClaimAsync(TimeSpan.FromMinutes(2), default));

        var deferred = ServiceBusPublisherTests.CreateLease("TankParameterDefinitionsUpdated", Guid.NewGuid(), 2);
        var poison = ServiceBusPublisherTests.CreateLease("Unsupported", Guid.NewGuid(), 1);
        await InsertAsync(admin, deferred);
        await InsertAsync(admin, poison);
        sender.Failure = new ServiceBusException("Synthetic outage", ServiceBusFailureReason.ServiceTimeout);
        var relay = new AquariumOutboxRelay(firstStore, publisher);
        Assert.Equal(new OutboxRelayResult(0, 1, 1, 0), await relay.RunAsync(default));
        Assert.Equal(new OutboxRelayResult(0, 0, 0, 0), await relay.RunAsync(default));
        Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox] WHERE [Id] = {deferred.Id}
            AND [NextAttemptAtUtc] > SYSUTCDATETIME() AND [LastFailureCode] = N'broker-send-failed'
            AND [AttemptCount] = 1 AND [PublishedAtUtc] IS NULL
            """).SingleAsync());
        Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox] WHERE [Id] = {poison.Id}
            AND [QuarantinedAtUtc] IS NOT NULL AND [LastFailureCode] = N'unsupported-event-type'
            AND [PublishedAtUtc] IS NULL
            """).SingleAsync());

        await admin.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [Aquarium].[Outbox] SET [NextAttemptAtUtc] = DATEADD(second, -1, SYSUTCDATETIME()) WHERE [Id] = {deferred.Id}");
        sender.Failure = null;
        Assert.Equal(new OutboxRelayResult(1, 0, 0, 0), await relay.RunAsync(default));
        Assert.Equal(deferred.Id.ToString("D"), sender.Messages[2].MessageId);
        Assert.Equal(2, await admin.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox] WHERE [Id] IN ({initial.Id}, {deferred.Id})
                AND [PublishedAtUtc] IS NOT NULL AND [LeaseId] IS NULL AND [LastFailureCode] IS NULL
            """).SingleAsync());

        var runtime = first.ServiceProvider.GetRequiredService<AquariumDbContext>();
        await Assert.ThrowsAsync<SqlException>(() =>
            runtime.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM [Aquarium].[Users]").SingleAsync());
        await Assert.ThrowsAsync<SqlException>(() =>
            runtime.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox]").SingleAsync());
    }

    private static Task InsertAsync(AquariumDbContext admin, OutboxLease row) =>
        admin.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT [Aquarium].[Outbox] ([Id], [Type], [Payload], [OccurredAtUtc])
            VALUES ({row.Id}, {row.Type}, {row.Payload}, {row.OccurredAtUtc});
            """);

    private sealed class RuntimePrincipal : DbConnectionInterceptor
    {
        public override async Task ConnectionOpenedAsync(
            DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "EXECUTE AS USER = 'AquariumLocalOutboxWorker'";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private sealed class LocalSqlFactAttribute : FactAttribute
    {
        public LocalSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL")))
            {
                Skip = "Requires the Local Aquarium SQL fixture.";
            }
        }
    }
}