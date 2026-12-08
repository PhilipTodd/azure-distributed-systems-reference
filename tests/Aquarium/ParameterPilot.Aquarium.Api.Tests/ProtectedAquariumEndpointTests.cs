using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed partial class ProtectedAquariumEndpointTests
{
    private const string Profile = "/api/v1/me/profile";
    private const string Tanks = "/api/v1/tanks";
    private const string Key = "tank-create-key-0001";
    private const string TankBody = """
        {"name":" Reef ","waterType":"marine","timezone":"Australia/Sydney",
         "operatingWaterVolume":{"value":1.234567,"unitCode":"gal-US"}}
        """;

    [Fact]
    public async Task ProfileIsSelfScopedAndRequiresAnExplicitChoice()
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        using var before = await SendAsync(client, HttpMethod.Get, Profile, fixture.OwnerRead);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal("{\"completed\":false}", await before.Content.ReadAsStringAsync());
        Assert.True(before.Headers.CacheControl?.NoStore);

        foreach (var preference in new[] { "metric", "usCustomary", "ukImperial" })
        {
            var payload = $$"""{"measurementSystem":"{{preference}}"}""";
            using var update = await SendAsync(client, HttpMethod.Put, Profile, fixture.OwnerWrite, payload);
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            await AssertProfileAsync(update, preference);

            using var read = await SendAsync(client, HttpMethod.Get, Profile, fixture.OwnerRead);
            await AssertProfileAsync(read, preference);
        }

        using var other = await SendAsync(client, HttpMethod.Get, Profile, fixture.OtherRead);
        Assert.Equal("{\"completed\":false}", await other.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateRequiresProfileAndReplaysOriginalResponseOnlyForTheOwner()
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        using var gated = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, TankBody, Key);
        await AssertProblemAsync(gated, HttpStatusCode.UnprocessableEntity, "profile-incomplete");

        await CompleteProfileAsync(client, fixture.OwnerWrite);
        using var create = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, TankBody, Key);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var responseBody = await create.Content.ReadAsStringAsync();
        var tank = JsonNode.Parse(responseBody)!.AsObject();
        Assert.Equal(6, tank.Count);
        Assert.Equal("Reef", (string?)tank["name"]);
        Assert.Equal("Australia/Sydney", (string?)tank["timezone"]);
        Assert.Equal("marine", (string?)tank["waterType"]);
        Assert.EndsWith("Z", (string)tank["createdAt"]!);
        Assert.Equal(1.234567m, (decimal)tank["operatingWaterVolume"]!["value"]!);
        Assert.Equal("gal-US", (string?)tank["operatingWaterVolume"]!["unitCode"]);
        Assert.NotNull(create.Headers.ETag);
        var location = Assert.IsType<Uri>(create.Headers.Location);
        Assert.Equal($"{Tanks}/{(string?)tank["id"]}", location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString);

        var reordered = """
            {"timezone":"Australia/Sydney","operatingWaterVolume":{"unitCode":"gal-US","value":1234567e-6},
             "waterType":"marine","name":"Reef"}
            """;
        using var replay = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, reordered, Key);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal(create.Headers.Location, replay.Headers.Location);
        Assert.Equal(create.Headers.ETag, replay.Headers.ETag);
        Assert.Equal(responseBody, await replay.Content.ReadAsStringAsync());

        using var conflict = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite,
            TankBody.Replace("Reef", "Different", StringComparison.Ordinal), Key);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict, "idempotency-key-payload-conflict");
        Assert.Equal(1, fixture.Stores.TankCount);

        using var read = await SendAsync(client, HttpMethod.Get, location.ToString(), fixture.OwnerRead);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(create.Headers.ETag, read.Headers.ETag);
        Assert.Equal(responseBody, await read.Content.ReadAsStringAsync());

        using var inaccessible = await SendAsync(client, HttpMethod.Get, location.ToString(), fixture.OtherRead);
        using var absent = await SendAsync(client, HttpMethod.Get, $"{Tanks}/{Guid.NewGuid():D}", fixture.OtherRead);
        Assert.Equal(await AssertProblemAsync(absent, HttpStatusCode.NotFound, "tank-not-found"),
            await AssertProblemAsync(inaccessible, HttpStatusCode.NotFound, "tank-not-found"));

        using var otherGated = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OtherWrite, TankBody, Key);
        await AssertProblemAsync(otherGated, HttpStatusCode.UnprocessableEntity, "profile-incomplete");
        await CompleteProfileAsync(client, fixture.OtherWrite);
        using var otherCreate = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OtherWrite, TankBody, Key);
        Assert.Equal(HttpStatusCode.Created, otherCreate.StatusCode);
        Assert.NotEqual(create.Headers.Location, otherCreate.Headers.Location);
        Assert.Equal(2, fixture.Stores.TankCount);
    }

    [Fact]
    public async Task AuthAndScopeFailuresReturnSafeProblems()
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        using var anonymous = await SendAsync(client, HttpMethod.Get, Profile, null);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized, "authentication-required");
        Assert.Contains(anonymous.Headers.WwwAuthenticate, value => value.Scheme == "Bearer");

        using var invalid = await SendAsync(client, HttpMethod.Get, Profile, "invalid-token");
        await AssertProblemAsync(invalid, HttpStatusCode.Unauthorized, "authentication-required");
        using var readOnWrite = await SendAsync(client, HttpMethod.Put, Profile, fixture.OwnerRead, "{}");
        await AssertProblemAsync(readOnWrite, HttpStatusCode.Forbidden, "forbidden");
        using var trackingOnUi = await SendAsync(client, HttpMethod.Get, Profile, fixture.TrackingRead);
        await AssertProblemAsync(trackingOnUi, HttpStatusCode.Forbidden, "forbidden");
        using var unmapped = await SendAsync(client, HttpMethod.Get, Profile, fixture.UnmappedRead);
        await AssertProblemAsync(unmapped, HttpStatusCode.Forbidden, "aquarium-user-unavailable");
        using var invalidTank = await SendAsync(client, HttpMethod.Get, $"{Tanks}/bad-id", fixture.OwnerRead);
        await AssertProblemAsync(invalidTank, HttpStatusCode.BadRequest, "invalid-request");
    }

    [Theory]
    [InlineData("{", 400, "invalid-request")]
    [InlineData("{}", 400, "invalid-request")]
    [InlineData("{\"measurementSystem\":null}", 400, "invalid-request")]
    [InlineData("{\"measurementSystem\":\"metric\",\"measurementSystem\":\"ukImperial\"}", 400, "invalid-request")]
    [InlineData("{\"measurementSystem\":\"metric\",\"ownerUserId\":\"forged\"}", 400, "invalid-request")]
    [InlineData("{\"measurementSystem\":\"private-value\"}", 422, "measurement-preference-invalid")]
    public async Task InvalidProfileRequestsReturnSafeProblems(string body, int status, string code)
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        using var response = await SendAsync(client, HttpMethod.Put, Profile, fixture.OwnerWrite, body);
        await AssertProblemAsync(response, (HttpStatusCode)status, code);
        Assert.DoesNotContain("private-value", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"Australia/Sydney\",\"ownerUserId\":\"forged\"}", 400, "invalid-request")]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"Australia/Sydney\",\"operatingWaterVolume\":null}", 400, "invalid-request")]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"Australia/Sydney\",\"operatingWaterVolume\":{\"value\":\"1\",\"unitCode\":\"L\"}}", 400, "invalid-request")]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"private-zone\"}", 422, "tank-timezone-invalid")]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"Australia/Sydney\",\"operatingWaterVolume\":{\"value\":1.23456700000000000000000000001,\"unitCode\":\"L\"}}", 422, "tank-volume-out-of-range")]
    [InlineData("{\"name\":\"Tank\",\"waterType\":\"marine\",\"timezone\":\"Australia/Sydney\",\"operatingWaterVolume\":{\"value\":1,\"unitCode\":\"gal\"}}", 422, "tank-volume-unit-invalid")]
    public async Task InvalidTankBodiesNeverPersist(string body, int status, string code)
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        await CompleteProfileAsync(client, fixture.OwnerWrite);
        using var response = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, body, Key);
        await AssertProblemAsync(response, (HttpStatusCode)status, code);
        Assert.DoesNotContain("private-zone", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, fixture.Stores.TankCount);
    }

    [Fact]
    public async Task WriteRequestsEnforceMediaTypeBodyLimitAndKey()
    {
        using var fixture = new AquariumEndpointHost();
        using var client = fixture.CreateSecureClient();
        using var noKey = await SendAsync(client, HttpMethod.Post, Tanks, fixture.OwnerWrite, TankBody);
        await AssertProblemAsync(noKey, HttpStatusCode.BadRequest, "invalid-request");

        using var oversized = await SendAsync(client, HttpMethod.Put, Profile, fixture.OwnerWrite, new string(' ', 65_537));
        await AssertProblemAsync(oversized, HttpStatusCode.RequestEntityTooLarge, "request-too-large");

        using var request = new HttpRequestMessage(HttpMethod.Put, Profile)
        {
            Content = new StreamContent(new NonSeekableMemoryStream(new byte[65_537]))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.OwnerWrite);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.TransferEncodingChunked = true;
        Assert.Null(request.Content.Headers.ContentLength);
        using var oversizedStream = await client.SendAsync(request);
        await AssertProblemAsync(oversizedStream, HttpStatusCode.RequestEntityTooLarge, "request-too-large");

        using var compressed = new HttpRequestMessage(HttpMethod.Put, Profile)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        compressed.Content.Headers.ContentEncoding.Add("gzip");
        compressed.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fixture.OwnerWrite);
        using var unsupported = await client.SendAsync(compressed);
        await AssertProblemAsync(unsupported, HttpStatusCode.UnsupportedMediaType, "unsupported-media-type");
    }

    private static async Task AssertProfileAsync(HttpResponseMessage response, string preference)
    {
        var profile = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        Assert.Equal(2, profile.Count);
        Assert.True((bool)profile["completed"]!);
        Assert.Equal(preference, (string?)profile["measurementSystem"]);
    }

    private static async Task CompleteProfileAsync(HttpClient client, string token)
    {
        using var response = await SendAsync(client, HttpMethod.Put, Profile, token, """{"measurementSystem":"metric"}""");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<string> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        Assert.Equal((int)status, (int)body["status"]!);
        Assert.Equal(code, (string?)body["code"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)body["traceId"]));
        Assert.False(body.ContainsKey("detail"));
        body.Remove("traceId");
        return body.ToJsonString();
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string path, string? token, string? body = null, string? key = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request);
    }

    private sealed class NonSeekableMemoryStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }
}