using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ParameterPilot.Aquarium.Api.Auth;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace ParameterPilot.Aquarium.Api.Tests;

public sealed class ExternalIdentityTests
{
    private const string Tenant = "11111111-1111-1111-1111-111111111111";
    private const string Aquarium = "22222222-2222-2222-2222-222222222222";
    private const string Ui = "33333333-3333-3333-3333-333333333333";
    private const string Tracking = "44444444-4444-4444-4444-444444444444";
    private const string Subject = "55555555-5555-5555-5555-555555555555";
    private const string OtherTenant = "66666666-6666-6666-6666-666666666666";
    private const string Issuer = $"https://{Tenant}.ciamlogin.com/{Tenant}/v2.0";

    [Theory]
    [InlineData("/ui/read", "ui", "Aquarium.Read", HttpStatusCode.OK)]
    [InlineData("/ui/read", "ui", "Aquarium.Write", HttpStatusCode.Forbidden)]
    [InlineData("/ui/write", "ui", "Aquarium.Read Aquarium.Write", HttpStatusCode.OK)]
    [InlineData("/ui/write", "ui", "Aquarium.Read", HttpStatusCode.Forbidden)]
    [InlineData("/ui/read", "ui", "Aquarium.ReadOther", HttpStatusCode.Forbidden)]
    [InlineData("/ui/read", "ui", "aquarium.read", HttpStatusCode.Forbidden)]
    [InlineData("/ui/read", "tracking", "Aquarium.Read", HttpStatusCode.Forbidden)]
    [InlineData("/ui/write", "tracking", "Aquarium.Write", HttpStatusCode.Forbidden)]
    [InlineData("/tracking/read", "tracking", "Aquarium.Read", HttpStatusCode.OK)]
    [InlineData("/tracking/read", "ui", "Aquarium.Read", HttpStatusCode.Forbidden)]
    [InlineData("/tracking/read", "tracking", "Aquarium.Write", HttpStatusCode.Forbidden)]
    [InlineData("/tracking/read", "unknown", "Aquarium.Read", HttpStatusCode.Forbidden)]
    public async Task PoliciesRequireExactDelegatedScopesAndApprovedCaller(
        string path, string caller, string scopes, HttpStatusCode expected)
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var store = new IdentityStore();
        await using var app = await StartAsync(key, store);
        using var client = app.GetTestClient();
        var callerId = caller switch { "ui" => Ui, "tracking" => Tracking, _ => OtherTenant };
        using var response = await SendAsync(client, path, CreateToken(key, callerId, scopes));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK ? 1 : 0, store.LookupCount);
        if (expected == HttpStatusCode.OK)
        {
            Assert.Equal(store.InternalId.Value.ToString("D"), await response.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData("missing-token")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    [InlineData("extra-audience")]
    [InlineData("bad-signature")]
    [InlineData("expired")]
    [InlineData("not-yet-valid")]
    [InlineData("unsigned")]
    [InlineData("wrong-tenant")]
    [InlineData("missing-tenant")]
    [InlineData("missing-object")]
    [InlineData("duplicate-object")]
    [InlineData("malformed-object")]
    [InlineData("wrong-version")]
    public async Task InvalidCredentialsAreRejectedBeforeIdentityLookup(string scenario)
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        using var otherRsa = RSA.Create(2048);
        var wrongKey = new RsaSecurityKey(otherRsa) { KeyId = key.KeyId };
        var store = new IdentityStore();
        await using var app = await StartAsync(key, store);
        using var client = app.GetTestClient();

        var token = scenario == "missing-token" ? null : CreateToken(
            scenario == "bad-signature" ? wrongKey : key, Ui, "Aquarium.Read", scenario);
        using var response = await SendAsync(client, "/ui/read", token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("error_description", response.Headers.WwwAuthenticate.ToString());
        Assert.Equal(0, store.LookupCount);
    }

    [Fact]
    public async Task AppOnlyAndUnmappedSubjectsCannotResolveAnInternalUser()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var store = new IdentityStore();
        await using var app = await StartAsync(key, store);
        using var client = app.GetTestClient();

        using var workload = await SendAsync(client, "/ui/read", CreateToken(key, Ui, null, "app-only"));
        Assert.True(workload.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized);
        Assert.Equal(0, store.LookupCount);

        using var impersonation = await SendAsync(client, "/ui/read", CreateToken(key, Ui, "Aquarium.Read", "app-only"));
        Assert.Equal(HttpStatusCode.Forbidden, impersonation.StatusCode);
        Assert.Equal(0, store.LookupCount);

        using var mapped = await SendAsync(client, "/ui/read", CreateToken(key, Ui, "Aquarium.Read"));
        using var changedEmail = await SendAsync(client, "/ui/read", CreateToken(key, Ui, "Aquarium.Read", "changed-email"));
        Assert.Equal(HttpStatusCode.OK, mapped.StatusCode);
        Assert.Equal(HttpStatusCode.OK, changedEmail.StatusCode);
        Assert.Equal(await mapped.Content.ReadAsStringAsync(), await changedEmail.Content.ReadAsStringAsync());

        using var unmapped = await SendAsync(client, "/ui/read", CreateToken(key, Ui, "Aquarium.Read", "unmapped-object"));
        Assert.Equal(HttpStatusCode.Forbidden, unmapped.StatusCode);
        Assert.Equal(3, store.LookupCount);
    }

    [Fact]
    public async Task UnconfiguredApiKeepsLivenessAndRejectsBearerTokens()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        var store = new IdentityStore();
        await using var app = await StartAsync(key, store, configureIdentity: false);
        using var client = app.GetTestClient();
        using var health = await client.GetAsync("/health/live");
        using var protectedResponse = await SendAsync(client, "/ui/read", CreateToken(key, Ui, "Aquarium.Read"));

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);
        Assert.Equal(0, store.LookupCount);
    }

    private static async Task<WebApplication> StartAsync(
        SecurityKey key, IdentityStore store, bool configureIdentity = true)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        if (configureIdentity)
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalIdentity:Instance"] = "https://aquarium-test.ciamlogin.com/",
                ["ExternalIdentity:TenantId"] = Tenant,
                ["ExternalIdentity:ClientId"] = Aquarium,
                ["ExternalIdentity:UiClientId"] = Ui,
                ["ExternalIdentity:TrackingClientId"] = Tracking
            });
        }

        builder.Services.AddAquariumAuthentication(builder.Configuration);
        builder.Services.AddSingleton<IUserIdentityStore>(store);
        if (configureIdentity)
        {
            var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
            metadata.SigningKeys.Add(key);
            builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata));
        }

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/health/live", () => Results.Ok());
        app.MapGet("/ui/read", ResolveAsync).RequireAuthorization(AquariumAuthentication.UiRead);
        app.MapGet("/ui/write", ResolveAsync).RequireAuthorization(AquariumAuthentication.UiWrite);
        app.MapGet("/tracking/read", ResolveAsync).RequireAuthorization(AquariumAuthentication.TrackingRead);
        await app.StartAsync();
        return app;
    }

    private static async Task<IResult> ResolveAsync(ICurrentUserAccessor users, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await users.GetRequiredUserIdAsync(cancellationToken);
            return Results.Text(userId.Value.ToString("D"));
        }
        catch (CurrentUserNotFoundException)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static string CreateToken(SecurityKey key, string caller, string? scopes, string? scenario = null)
    {
        var claims = new List<Claim>
        {
            new("azp", caller),
            new("sub", "same-application-subject"),
            new("email", scenario == "changed-email" ? "changed@example.invalid" : "same@example.invalid"),
            new("ver", scenario == "wrong-version" ? "1.0" : "2.0")
        };
        if (scenario != "missing-tenant")
        {
            claims.Add(new Claim("tid", scenario == "wrong-tenant" ? OtherTenant : Tenant));
        }
        if (scenario != "missing-object")
        {
            claims.Add(new Claim("oid", scenario switch
            {
                "malformed-object" => "invalid",
                "unmapped-object" => OtherTenant,
                _ => Subject
            }));
        }
        if (scenario == "duplicate-object")
        {
            claims.Add(new Claim("oid", OtherTenant));
        }
        if (scenario == "app-only")
        {
            claims.Add(new Claim("idtyp", "app"));
            claims.Add(new Claim("roles", "Aquarium.Read"));
        }
        if (scopes is not null)
        {
            claims.Add(new Claim("scp", scopes));
        }

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            scenario == "wrong-issuer" ? "https://untrusted.example.invalid/v2.0" : Issuer,
            scenario == "wrong-audience" ? Tracking : Aquarium,
            claims,
            scenario == "not-yet-valid" ? now.AddMinutes(10) : now.AddMinutes(-20),
            scenario == "expired" ? now.AddMinutes(-10) : now.AddMinutes(20),
            scenario == "unsigned" ? null : new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        if (scenario == "extra-audience")
        {
            token.Payload["aud"] = new[] { Aquarium, Tracking };
        }

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class IdentityStore : IUserIdentityStore
    {
        public UserId InternalId { get; } = UserId.New();
        public int LookupCount { get; private set; }

        public Task<UserId?> FindUserIdAsync(ExternalIdentity identity, CancellationToken cancellationToken)
        {
            LookupCount++;
            return Task.FromResult<UserId?>(identity.TenantId == Tenant && identity.ObjectId == Subject ? InternalId : null);
        }
    }
}