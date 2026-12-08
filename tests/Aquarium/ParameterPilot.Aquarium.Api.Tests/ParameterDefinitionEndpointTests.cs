using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed partial class ProtectedAquariumEndpointTests
{
    [Fact]
    public async Task DefinitionRoutesRejectTheWrongCallerBeforeAccessingStores()
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        var tankId = Guid.NewGuid();
        var selection = $"/api/v1/tanks/{tankId:D}/parameter-definitions";
        var validation = $"/internal/v1/tanks/{tankId:D}/measurement-validation-context";

        using var trackingOnDiscovery = await SendAsync(client, HttpMethod.Get, selection, fixture.TrackingRead);
        await AssertProblemAsync(trackingOnDiscovery, HttpStatusCode.Forbidden, "forbidden");
        using var readOnSelection = await SendAsync(client, HttpMethod.Put, selection + "/selection", fixture.OwnerRead);
        await AssertProblemAsync(readOnSelection, HttpStatusCode.Forbidden, "forbidden");
        using var uiOnValidation = await SendAsync(client, HttpMethod.Post, validation, fixture.OwnerRead);
        await AssertProblemAsync(uiOnValidation, HttpStatusCode.Forbidden, "forbidden");
        using var missing = await SendAsync(client, HttpMethod.Post, validation, null);
        await AssertProblemAsync(missing, HttpStatusCode.Unauthorized, "authentication-required");
    }

    [LocalAquariumSqlFact]
    public async Task SelectionAndBatchValidationUseCurrentAuthoritativeSqlDefinitions()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PP_AQUARIUM_TEST_SQL"));
        Assert.Matches(@"^(tcp:)?127\.0\.0\.1,[0-9]+$", connection.DataSource);
        Assert.Equal("ReferenceProjectsDb", connection.InitialCatalog);
        connection.Pooling = false;
        using var fixture = new AquariumEndpointHost(connection.ConnectionString, useSqlRuntimePrincipal: true);
        using var client = fixture.CreateSecureClient();
        var options = new DbContextOptionsBuilder<AquariumDbContext>().UseSqlServer(connection.ConnectionString).Options;
        await using var sql = new AquariumDbContext(options);
        var owner = fixture.Stores.Owner;
        var other = fixture.Stores.Other;
        sql.AddRange(owner, other);
        await sql.SaveChangesAsync();

        var ownerId = owner.Id.Value;
        var otherId = other.Id.Value;
        var ownerText = ownerId.ToString("D");
        var pH = Guid.Parse("b1ba0000-0000-4000-8000-000000000001");
        var tan = Guid.Parse("b1ba0000-0000-4000-8000-000000000002");
        var testDefinition = Guid.NewGuid();

        try
        {
            await CompleteProfileAsync(client, fixture.OwnerWrite);
            using var created = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, TankBody, Key);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var tankPath = Assert.IsType<Uri>(created.Headers.Location).OriginalString;
            var tankId = Guid.Parse(tankPath[(tankPath.LastIndexOf('/') + 1)..]);
            var selection = $"{tankPath}/parameter-definitions";
            var validation = $"/internal/v1/tanks/{tankId:D}/measurement-validation-context";
            var initialTag = Assert.IsType<EntityTagHeaderValue>(created.Headers.ETag).Tag;
            var seedCount = await sql.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[ParameterDefinitionRevisions]
                WHERE [Revision] = 1 AND LEFT(CONVERT(nvarchar(36), [DefinitionId]), 8) = N'b1ba0000'
                """).SingleAsync();
            Assert.Equal(12, seedCount);

            using var empty = await SendAsync(client, HttpMethod.Get, selection, fixture.OwnerRead);
            Assert.Empty((await JsonAsync(empty))["definitions"]!.AsArray());

            using var unavailable = await SendAsync(client, HttpMethod.Get, selection, fixture.OtherRead);
            await AssertProblemAsync(unavailable, HttpStatusCode.NotFound, "tank-not-found");

            using var badTag = await ReplaceAsync(client, selection, fixture.OwnerWrite, "W/\"1\"", [pH]);
            await AssertProblemAsync(badTag, HttpStatusCode.BadRequest, "invalid-request");
            using var duplicate = await ReplaceAsync(client, selection, fixture.OwnerWrite, initialTag, [pH, pH]);
            await AssertProblemAsync(duplicate, HttpStatusCode.BadRequest, "invalid-request");

            using var update = await ReplaceAsync(client, selection, fixture.OwnerWrite, initialTag, [pH, tan]);
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            var secondTag = Assert.IsType<EntityTagHeaderValue>(update.Headers.ETag).Tag;
            Assert.NotEqual(initialTag, secondTag);
            using var staleTag = await ReplaceAsync(client, selection, fixture.OwnerWrite, initialTag, [pH]);
            await AssertProblemAsync(staleTag, HttpStatusCode.PreconditionFailed, "tank-revision-stale");

            using var discovery = await SendAsync(client, HttpMethod.Get, selection, fixture.OwnerRead);
            var rules = (await JsonAsync(discovery))["definitions"]!.AsArray();
            Assert.Equal(2, rules.Count);
            Assert.Equal("pH", (string?)rules[0]!["allowedUnits"]![0]!["unitCode"]);
            Assert.Null(rules[0]!["allowedUnits"]![0]!["minimum"]);
            Assert.Equal("mg/L-as-N", (string?)rules[1]!["allowedUnits"]![0]!["unitCode"]);

            using var response = await ValidateAsync(client, validation, fixture.TrackingRead, [(tan, 1)]);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            var batch = await JsonAsync(response);
            Assert.Equal(tankId, (Guid)batch["tankId"]!);
            Assert.True((bool)batch["profileCompleted"]!);
            Assert.Equal(tan, (Guid)Assert.Single(batch["definitions"]!.AsArray())!["parameterDefinitionId"]!);

            using var invalidBatch = await ValidateAsync(client, validation, fixture.TrackingRead, [(tan, 1), (Guid.NewGuid(), 1)]);
            await AssertProblemAsync(invalidBatch, HttpStatusCode.UnprocessableEntity, "parameter-definition-ineligible");
            using var duplicateBatch = await ValidateAsync(client, validation, fixture.TrackingRead, [(tan, 1), (tan, 2)]);
            await AssertProblemAsync(duplicateBatch, HttpStatusCode.BadRequest, "invalid-request");
            using var emptyBatch = await ValidateAsync(client, validation, fixture.TrackingRead, []);
            await AssertProblemAsync(emptyBatch, HttpStatusCode.BadRequest, "invalid-request");
            using var staleBatch = await ValidateAsync(client, validation, fixture.TrackingRead, [(tan, 2)]);
            await AssertProblemAsync(staleBatch, HttpStatusCode.Conflict, "parameter-definition-revision-stale");

            await sql.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [Aquarium].[ParameterDefinitions] ([Id], [IsActive]) VALUES ({testDefinition}, 1);
                INSERT INTO [Aquarium].[ParameterDefinitionRevisions] ([DefinitionId], [Revision], [RulesJson])
                    SELECT {testDefinition}, 1, JSON_MODIFY([RulesJson], '$.parameterDefinitionId', CONVERT(nvarchar(36), {testDefinition}))
                    FROM [Aquarium].[ParameterDefinitionRevisions] WHERE [DefinitionId] = {pH} AND [Revision] = 1;
                """);
            using var changed = await ReplaceAsync(client, selection, fixture.OwnerWrite, secondTag, [pH, testDefinition]);
            Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
            var thirdTag = Assert.IsType<EntityTagHeaderValue>(changed.Headers.ETag).Tag;

            await sql.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [Aquarium].[ParameterDefinitionRevisions] ([DefinitionId], [Revision], [RulesJson])
                    SELECT [DefinitionId], 2, JSON_MODIFY([RulesJson], '$.definitionRevision', 2)
                    FROM [Aquarium].[ParameterDefinitionRevisions] WHERE [DefinitionId] = {testDefinition} AND [Revision] = 1;
                """);
            using var oldRules = await ValidateAsync(client, validation, fixture.TrackingRead, [(testDefinition, 1)]);
            await AssertProblemAsync(oldRules, HttpStatusCode.Conflict, "parameter-definition-revision-stale");
            using var currentRules = await ValidateAsync(client, validation, fixture.TrackingRead, [(testDefinition, 2)]);
            Assert.Equal(HttpStatusCode.OK, currentRules.StatusCode);
            Assert.Equal(2, (int)Assert.Single((await JsonAsync(currentRules))["definitions"]!.AsArray())!["definitionRevision"]!);

            await sql.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [Aquarium].[ParameterDefinitions] SET [IsActive] = 0 WHERE [Id] = {testDefinition}");
            using var retired = await ValidateAsync(client, validation, fixture.TrackingRead, [(testDefinition, 2)]);
            await AssertProblemAsync(retired, HttpStatusCode.UnprocessableEntity, "parameter-definition-ineligible");

            using var wrongOwner = await ValidateAsync(client, validation, fixture.OtherTrackingRead, [(pH, 1)]);
            await AssertProblemAsync(wrongOwner, HttpStatusCode.NotFound, "tank-not-found");

            await sql.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [Aquarium].[Users] SET [MeasurementPreference] = NULL WHERE [Id] = {ownerId}");
            using var incomplete = await ValidateAsync(client, validation, fixture.TrackingRead, [(pH, 1)]);
            await AssertProblemAsync(incomplete, HttpStatusCode.UnprocessableEntity, "profile-incomplete");
            using var updateIncomplete = await ReplaceAsync(client, selection, fixture.OwnerWrite, thirdTag, []);
            await AssertProblemAsync(updateIncomplete, HttpStatusCode.UnprocessableEntity, "profile-incomplete");
            await CompleteProfileAsync(client, fixture.OwnerWrite);

            var attempts = await Task.WhenAll(
                ReplaceAsync(client, selection, fixture.OwnerWrite, thirdTag, []),
                ReplaceAsync(client, selection, fixture.OwnerWrite, thirdTag, []));
            using var clear = Assert.Single(attempts, result => result.StatusCode == HttpStatusCode.OK);
            using var lost = Assert.Single(attempts, result => result.StatusCode != HttpStatusCode.OK);
            await AssertProblemAsync(lost, HttpStatusCode.PreconditionFailed, "tank-revision-stale");
            Assert.Empty((await JsonAsync(clear))["definitions"]!.AsArray());
            using var deselected = await ValidateAsync(client, validation, fixture.TrackingRead, [(pH, 1)]);
            await AssertProblemAsync(deselected, HttpStatusCode.UnprocessableEntity, "parameter-definition-ineligible");

            Assert.Equal(3, await sql.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value] FROM [Aquarium].[Outbox]
                WHERE [Type] = N'TankParameterDefinitionsUpdated' AND JSON_VALUE([Payload], '$.ActorUserId.Value') = {ownerText}
                """).SingleAsync());
        }
        finally
        {
            await sql.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM [Aquarium].[Outbox] WHERE JSON_VALUE([Payload], '$.OwnerUserId.Value') = {ownerText}
                    OR JSON_VALUE([Payload], '$.ActorUserId.Value') = {ownerText};
                DELETE FROM [Aquarium].[Tanks] WHERE [OwnerUserId] = {ownerId};
                DELETE FROM [Aquarium].[Users] WHERE [Id] IN ({ownerId}, {otherId});
                DELETE FROM [Aquarium].[ParameterDefinitionRevisions] WHERE [DefinitionId] = {testDefinition};
                DELETE FROM [Aquarium].[ParameterDefinitions] WHERE [Id] = {testDefinition};
                """);
        }
    }

    private static async Task<HttpResponseMessage> ReplaceAsync(
        HttpClient client, string path, string token, string tag, Guid[] ids)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path + "/selection")
        {
            Content = JsonContent.Create(new { parameterDefinitionIds = ids })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.IfMatch.ParseAdd(tag);
        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> ValidateAsync(
        HttpClient client, string path, string token, (Guid Id, int Revision)[] pairs)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(new
            {
                definitions = pairs.Select(pair =>
                    new { parameterDefinitionId = pair.Id, definitionRevision = pair.Revision })
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private static async Task<JsonObject> JsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
}