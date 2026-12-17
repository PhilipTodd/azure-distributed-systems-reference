using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed partial class ProtectedAquariumEndpointTests
{
    [Fact]
    public void ApiPreservesManagedIdentityConnectionSettingsWithoutConnecting()
    {
        using var host = new AquariumEndpointHost(
            "Server=example.database.windows.net;Database=ReferenceProjectsDb;" +
            "Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False");
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AquariumDbContext>();
        var settings = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        Assert.Equal(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity, settings.Authentication);
        Assert.False(settings.TrustServerCertificate);
        Assert.Empty(settings.Password);
    }

    private static AquariumEndpointHost CreateSqlApi(SqlConnectionStringBuilder fixture)
    {
        fixture.Pooling = false;
        if (Environment.GetEnvironmentVariable("PP_AQUARIUM_USE_RUNTIME_LOGIN") != "1")
        {
            return new AquariumEndpointHost(fixture.ConnectionString, useSqlRuntimePrincipal: true);
        }

        var settings = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        var runtime = new SqlConnectionStringBuilder(settings.GetConnectionString("Aquarium"));
        Assert.Equal(fixture.DataSource.Replace("tcp:", ""), runtime.DataSource);
        Assert.Equal("ReferenceProjectsDb", runtime.InitialCatalog);
        Assert.Equal("AquariumLocalRuntime", runtime.UserID);
        Assert.False(runtime.IntegratedSecurity);
        return new AquariumEndpointHost(runtime.ConnectionString);
    }

    [LocalAquariumSqlFact]
    public async Task RealSqlHostPersistsProfileAndReturnsTheSameOwnedTankOnReplay()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL"));
        Assert.Matches(@"^(tcp:)?127\.0\.0\.1,[0-9]+$", connection.DataSource);
        Assert.Equal("ReferenceProjectsDb", connection.InitialCatalog);

        using var fixture = CreateSqlApi(connection);
        using var client = fixture.CreateSecureClient();
        var options = new DbContextOptionsBuilder<AquariumDbContext>().UseSqlServer(connection.ConnectionString).Options;
        await using var admin = new AquariumDbContext(options);
        var owner = fixture.Stores.Owner;
        var other = fixture.Stores.Other;
        admin.AddRange(owner, other);
        await admin.SaveChangesAsync();

        var ownerId = owner.Id.Value;
        var otherId = other.Id.Value;
        var ownerText = ownerId.ToString("D");
        var key = Guid.NewGuid().ToString("N");
        try
        {
            await CompleteProfileAsync(client, fixture.OwnerWrite);
            using var profile = await SendAsync(client, HttpMethod.Get, Profile, fixture.OwnerRead);
            Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
            await AssertProfileAsync(profile, "metric");

            var unicodeName = string.Concat(Enumerable.Repeat(char.ConvertFromUtf32(0x1F420), 100));
            var json = JsonSerializer.Serialize(new { name = unicodeName, waterType = "marine", timezone = "Australia/Sydney" });
            using var created = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, json, key);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var uri = Assert.IsType<Uri>(created.Headers.Location).ToString();
            var initial = await created.Content.ReadAsStringAsync();
            using var parsed = JsonDocument.Parse(initial);
            Assert.Equal(unicodeName, parsed.RootElement.GetProperty("name").GetString());
            Assert.False(parsed.RootElement.TryGetProperty("operatingWaterVolume", out _));

            using var read = await SendAsync(client, HttpMethod.Get, uri, fixture.OwnerRead);
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
            Assert.Equal(initial, await read.Content.ReadAsStringAsync());
            using var replay = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, json, key);
            Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
            Assert.Equal(created.Headers.Location, replay.Headers.Location);
            Assert.Equal(created.Headers.ETag, replay.Headers.ETag);
            Assert.Equal(initial, await replay.Content.ReadAsStringAsync());

            using var denied = await SendAsync(client, HttpMethod.Get, uri, fixture.OtherRead);
            await AssertProblemAsync(denied, HttpStatusCode.NotFound, "tank-not-found");
            Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[TankCreationRequests] WHERE [OwnerId] = {ownerId}
                """).SingleAsync());
            Assert.Equal(1, await admin.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox]
                WHERE JSON_VALUE([Payload], '$.OwnerUserId.Value') = {ownerText}
                """).SingleAsync());
        }
        finally
        {
            await admin.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM [Aquarium].[Outbox] WHERE JSON_VALUE([Payload], '$.OwnerUserId.Value') = {ownerText};
                DELETE FROM [Aquarium].[Tanks] WHERE [OwnerUserId] = {ownerId};
                DELETE FROM [Aquarium].[Users] WHERE [Id] IN ({ownerId}, {otherId});
                """);
        }
    }

    private sealed class LocalAquariumSqlFactAttribute : FactAttribute
    {
        public LocalAquariumSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL")))
            {
                Skip = "Requires the Local Aquarium SQL fixture.";
            }
        }
    }
}
