using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using Xunit;

namespace ParameterPilot.Aquarium.Infrastructure.Tests;

public sealed class LocalSqlTests
{
    public static bool IsConfigured => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL"));

    [Fact(SkipUnless = nameof(IsConfigured), Skip = "Requires the Local Aquarium SQL fixture.")]
    public async Task ProfileAndTankStoresRoundTripAndCommitCreationOnce()
    {
        var configured = Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL")
            ?? throw new InvalidOperationException("Set PP_AQUARIUM_TEST_SQL as documented in local/README.md.");
        var connection = new SqlConnectionStringBuilder(configured);
        Assert.Matches(@"^(tcp:)?127\.0\.0\.1,[0-9]+$", connection.DataSource);
        Assert.Equal("ReferenceProjectsDb", connection.InitialCatalog);
        connection.Pooling = false; // The runtime fixture impersonates a database user for the session.
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<AquariumDbContext>()
            .UseSqlServer(connection.ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "Aquarium"))
            .Options;

        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var owner = User.Register(UserId.New(), new ExternalIdentity(Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D")), now);
        var otherId = UserId.New();
        var secondTenantUser = User.Register(UserId.New(),
            new ExternalIdentity(Guid.NewGuid().ToString("D"), owner.ExternalIdentity.ObjectId), now);
        var key = new IdempotencyKey(Guid.NewGuid().ToString("N"));
        var name = new TankName($"Local test {key.Value}");
        var zone = new TankTimeZone("Australia/Sydney");
        var volume = new WaterVolume(999_999.123456m, VolumeUnit.UsGallons);
        var fingerprint = new TankCreationRequestFingerprint(name.Value, WaterType.Marine, zone.IanaId, volume.Amount, volume.Unit);

        await using var admin = new AquariumDbContext(options);
        admin.AddRange(owner, secondTenantUser);
        await admin.SaveChangesAsync(cancellationToken);

        async Task<AquariumDbContext> OpenRuntimeAsync()
        {
            var db = new AquariumDbContext(options);
            try
            {
                await db.Database.OpenConnectionAsync(cancellationToken);
                await db.Database.ExecuteSqlRawAsync("EXECUTE AS USER = 'AquariumLocalRuntime'", cancellationToken);
                return db;
            }
            catch
            {
                await db.DisposeAsync();
                throw;
            }
        }

        try
        {
            await using var runtime = await OpenRuntimeAsync();
            var identities = new SqlUserIdentityStore(runtime);
            Assert.Equal(owner.Id, await identities.FindUserIdAsync(owner.ExternalIdentity, cancellationToken));
            Assert.Equal(secondTenantUser.Id,
                await identities.FindUserIdAsync(secondTenantUser.ExternalIdentity, cancellationToken));
            var unknownIdentity = new ExternalIdentity(Guid.NewGuid().ToString("D"), owner.ExternalIdentity.ObjectId);
            Assert.Null(await identities.FindUserIdAsync(unknownIdentity, cancellationToken));

            var profiles = new SqlUserProfileStore(runtime);
            var profile = Assert.IsType<User>(await profiles.LoadAsync(owner.Id, cancellationToken));
            profile.SetMeasurementPreference(MeasurementSystem.Metric, now);
            await profiles.SaveAsync(profile, cancellationToken);

            await using var secondRuntime = await OpenRuntimeAsync();
            var completed = Assert.IsType<User>(await new SqlUserProfileStore(secondRuntime).LoadAsync(owner.Id, cancellationToken));
            Assert.Equal(MeasurementSystem.Metric, completed.MeasurementPreference);

            Tank CreateCandidate() => Tank.Create(TankId.New(), completed, name, WaterType.Marine, zone, volume, now);
            var store = new SqlTankStore(runtime);
            var secondStore = new SqlTankStore(secondRuntime);
            var outcomes = await Task.WhenAll(
                store.CreateAsync(CreateCandidate(), key, fingerprint, cancellationToken),
                secondStore.CreateAsync(CreateCandidate(), key, fingerprint, cancellationToken));
            var created = Assert.Single(outcomes.OfType<CreateTankStorageOutcome.Created>()).Tank;
            var replay = Assert.Single(outcomes.OfType<CreateTankStorageOutcome.Replayed>()).Tank;
            Assert.Equal(created.Id, replay.Id);
            Assert.Equal(created.Revision, replay.Revision);
            Assert.IsType<CreateTankStorageOutcome.Conflict>(
                await store.CreateAsync(CreateCandidate(), key, fingerprint with { NormalizedName = "Different" }, cancellationToken));

            var stored = Assert.IsType<Tank>(await secondStore.FindOwnedByIdAsync(created.Id, owner.Id, cancellationToken));
            Assert.Equal(volume, stored.EstimatedVolume);
            Assert.Null(await secondStore.FindOwnedByIdAsync(created.Id, otherId, cancellationToken));
            Assert.Null(await secondStore.FindOwnedByIdAsync(TankId.New(), owner.Id, cancellationToken));

            var unknown = User.Register(otherId, new ExternalIdentity(Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D")), now);
            unknown.SetMeasurementPreference(MeasurementSystem.Metric, now);
            var rejected = Tank.Create(TankId.New(), unknown, name, WaterType.Marine, zone, volume, now);
            await using var failureContext = await OpenRuntimeAsync();
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                new SqlTankStore(failureContext).CreateAsync(rejected, key, fingerprint, cancellationToken));

            var ownerValue = owner.Id.Value;
            var otherValue = otherId.Value;
            var outboxMarker = $"%{key.Value}%";
            Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[TankCreationRequests]
                WHERE [OwnerId] IN ({ownerValue}, {otherValue})
                """).SingleAsync(cancellationToken));
            Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[Tanks]
                WHERE [OwnerUserId] IN ({ownerValue}, {otherValue})
                """).SingleAsync(cancellationToken));
            Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox] WHERE [Payload] LIKE {outboxMarker}
                """).SingleAsync(cancellationToken));
            await using var ddlProbe = await runtime.Database.BeginTransactionAsync(cancellationToken);
            var denied = await Assert.ThrowsAsync<SqlException>(() => runtime.Database.ExecuteSqlRawAsync(
                "CREATE TABLE [Aquarium].[RuntimeDdlProbe] (Id int NOT NULL)", cancellationToken));
            Assert.Contains(denied.Number, new[] { 262, 2760 });
        }
        finally
        {
            var ownerValue = owner.Id.Value;
            var outboxMarker = $"%{key.Value}%";
            await admin.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM [Aquarium].[Outbox] WHERE [Payload] LIKE {outboxMarker};
                DELETE FROM [Aquarium].[Tanks] WHERE [OwnerUserId] = {ownerValue};
                DELETE FROM [Aquarium].[Users] WHERE [Id] IN ({ownerValue}, {secondTenantUser.Id.Value});
                """, CancellationToken.None);
        }
    }
}