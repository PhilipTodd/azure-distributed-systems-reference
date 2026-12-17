using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed class SwaggerEndpointTests
{
    private const string Document = "/swagger/v1/swagger.json";
    private const string Callback = "/swagger/oauth2-redirect.html";
    private const string Resource = "api://22222222-2222-2222-2222-222222222222/";

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public async Task LocalDevelopmentServesInteractiveDocumentation(string address)
    {
        using var host = new AquariumEndpointHost();
        using var client = CreateClient(host.Server, address);
        using var launch = await client.GetAsync("/swagger");
        Assert.Equal(HttpStatusCode.MovedPermanently, launch.StatusCode);
        Assert.Contains("Swagger UI", await client.GetStringAsync("/swagger/index.html"));
        var script = await client.GetStringAsync("/swagger/index.js");
        Assert.Contains("./v1/swagger.json", script);
        Assert.Contains("33333333-3333-3333-3333-333333333333", script);
        Assert.Contains("https://localhost:7092" + Callback, script);
        Assert.Contains("\"usePkceWithAuthorizationCodeGrant\":true", script);
        Assert.Contains("\"response_mode\":\"fragment\"", script);
        Assert.DoesNotContain("\"persistAuthorization\":true", script);
        Assert.DoesNotContain("\"clientSecret\":\"", script);
        using var callback = await client.GetAsync(Callback);
        Assert.Equal(HttpStatusCode.OK, callback.StatusCode);
        Assert.True(callback.Headers.CacheControl?.NoStore);

        var document = JsonNode.Parse(await client.GetStringAsync(Document))!;
        Assert.Equal("bearer", document["components"]!["securitySchemes"]!["Bearer"]!["scheme"]!.GetValue<string>());
        var flows = document["components"]!["securitySchemes"]!["ExternalID"]!["flows"]!.AsObject();
        Assert.Single(flows);
        var flow = flows["authorizationCode"]!;
        const string authority = "https://aquarium-test.ciamlogin.com/11111111-1111-1111-1111-111111111111/oauth2/v2.0/";
        Assert.Equal(authority + "authorize", flow["authorizationUrl"]!.GetValue<string>());
        Assert.Equal(authority + "token", flow["tokenUrl"]!.GetValue<string>());
        Assert.Equal(2, flow["scopes"]!.AsObject().Count);
        Assert.NotNull(flow["scopes"]![Resource + "Aquarium.Read"]);
        Assert.NotNull(flow["scopes"]![Resource + "Aquarium.Write"]);
        var paths = document["paths"]!;
        foreach (var (path, item) in paths.AsObject())
        {
            foreach (var (method, operation) in item!.AsObject())
            {
                var requirements = operation!["security"]!.AsArray();
                Assert.Contains(requirements, entry => entry!["Bearer"] is not null);
                if (path.StartsWith("/internal/", StringComparison.Ordinal))
                {
                    Assert.Single(requirements);
                    Assert.Contains("Tracking only", operation["description"]!.GetValue<string>());
                    continue;
                }
                var scope = method == "get" ? "Aquarium.Read" : "Aquarium.Write";
                Assert.Equal(Resource + scope, requirements[0]!["ExternalID"]![0]!.GetValue<string>());
            }
        }
        Assert.NotNull(paths["/api/v1/me/profile"]!["get"]);
        Assert.NotNull(paths["/api/v1/tanks/{tankId}"]!["get"]);
        Assert.NotNull(paths["/api/v1/tanks/{tankId}/parameter-definitions"]!["get"]);
        AssertInput(paths["/api/v1/me/profile"]!["put"]!);
        AssertInput(paths["/api/v1/tanks"]!["post"]!, "Idempotency-Key");
        AssertInput(paths["/api/v1/tanks/{tankId}/parameter-definitions/selection"]!["put"]!, "If-Match");
        AssertInput(paths["/internal/v1/tanks/{tankId}/measurement-validation-context"]!["post"]!);
        using var profile = await client.GetAsync("/api/v1/me/profile");
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
    }

    [Theory]
    [InlineData("http://localhost:5196")]
    [InlineData("https://localhost:7093")]
    [InlineData("https://other.example:7092")]
    public async Task OnlyTheRegisteredOriginOffersSignIn(string origin)
    {
        using var host = new AquariumEndpointHost();
        using var client = CreateClient(host.Server, "127.0.0.1");
        client.BaseAddress = new Uri(origin);
        Assert.DoesNotContain("ExternalID", await client.GetStringAsync(Document));
        using var callback = await client.GetAsync(Callback);
        Assert.Equal(HttpStatusCode.NotFound, callback.StatusCode);
    }

    [Theory]
    [InlineData("Development", "192.0.2.1")]
    [InlineData("Development", null)]
    [InlineData("Staging", "127.0.0.1")]
    [InlineData("Production", "::1")]
    public async Task SwaggerRequiresLocalDevelopment(string environment, string? address)
    {
        using var host = new AquariumEndpointHost();
        using var factory = host.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = CreateClient(factory.Server, address);
        foreach (var path in new[] { "/swagger", "/swagger/index.html", "/swagger/swagger-ui.css", Document, Callback })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    private static HttpClient CreateClient(TestServer server, string? address) =>
        new(server.CreateHandler(context =>
            context.Connection.RemoteIpAddress = address is null ? null : IPAddress.Parse(address)))
        {
            BaseAddress = new Uri("https://localhost:7092")
        };

    private static void AssertInput(JsonNode operation, string? header = null)
    {
        Assert.NotNull(operation["requestBody"]!["content"]!["application/json"]!["schema"]);
        if (header is not null)
        {
            Assert.Contains(operation["parameters"]!.AsArray(), parameter =>
                parameter!["name"]!.GetValue<string>() == header &&
                parameter["in"]!.GetValue<string>() == "header" &&
                parameter["required"]!.GetValue<bool>());
        }
    }
}
