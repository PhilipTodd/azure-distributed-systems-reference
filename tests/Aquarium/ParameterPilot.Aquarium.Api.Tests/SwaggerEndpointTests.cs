using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed class SwaggerEndpointTests
{
    private const string Document = "/swagger/v1/swagger.json";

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
        Assert.Contains("./v1/swagger.json", await client.GetStringAsync("/swagger/index.js"));

        var document = JsonNode.Parse(await client.GetStringAsync(Document))!;
        Assert.Equal("bearer", document["components"]!["securitySchemes"]!["Bearer"]!["scheme"]!.GetValue<string>());
        Assert.NotNull(document["security"]![0]!["Bearer"]);
        var paths = document["paths"]!;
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
    [InlineData("Development", "192.0.2.1")]
    [InlineData("Development", null)]
    [InlineData("Staging", "127.0.0.1")]
    [InlineData("Production", "::1")]
    public async Task SwaggerRequiresLocalDevelopment(string environment, string? address)
    {
        using var host = new AquariumEndpointHost();
        using var factory = host.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = CreateClient(factory.Server, address);
        foreach (var path in new[] { "/swagger", "/swagger/index.html", "/swagger/swagger-ui.css", Document })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    private static HttpClient CreateClient(TestServer server, string? address) =>
        new(server.CreateHandler(context =>
            context.Connection.RemoteIpAddress = address is null ? null : IPAddress.Parse(address)))
        {
            BaseAddress = new Uri("https://localhost")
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
