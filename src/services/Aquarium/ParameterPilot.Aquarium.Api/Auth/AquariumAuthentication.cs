using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Api.Auth;

public static class AquariumAuthentication
{
    public const string UiRead = "Aquarium.UiRead";
    public const string UiWrite = "Aquarium.UiWrite";
    public const string TrackingRead = "Aquarium.TrackingRead";
    public const string SectionName = "ExternalIdentity";

    public static IServiceCollection AddAquariumAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var authentication = services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);
        var tenantId = Guid.Empty;
        var uiClientId = Guid.Empty;
        var trackingClientId = Guid.Empty;

        if (section.Exists())
        {
            tenantId = RequiredGuid(section, "TenantId");
            var audience = RequiredGuid(section, "ClientId");
            uiClientId = RequiredGuid(section, "UiClientId");
            trackingClientId = RequiredGuid(section, "TrackingClientId");
            if (uiClientId == trackingClientId || uiClientId == audience || trackingClientId == audience)
            {
                throw new InvalidOperationException("The Aquarium, UI and Tracking registration IDs must be distinct.");
            }

            var instance = section["Instance"];
            if (!Uri.TryCreate(instance, UriKind.Absolute, out var authority) ||
                authority.Scheme != Uri.UriSchemeHttps || !authority.IsDefaultPort ||
                !authority.Host.EndsWith(".ciamlogin.com", StringComparison.OrdinalIgnoreCase) ||
                authority.AbsolutePath != "/" || authority.Query.Length != 0 ||
                authority.Fragment.Length != 0 || authority.UserInfo.Length != 0)
            {
                throw new InvalidOperationException("ExternalIdentity:Instance must be a dedicated HTTPS ciamlogin.com host.");
            }

            var issuer = $"https://{tenantId:D}.ciamlogin.com/{tenantId:D}/v2.0";
            authentication.AddMicrosoftIdentityWebApi(section);
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = true;
                options.IncludeErrorDetails = false;
                var validation = options.TokenValidationParameters;
                validation.RequireSignedTokens = true;
                validation.RequireExpirationTime = true;
                validation.ValidateIssuerSigningKey = true;
                validation.ValidateLifetime = true;
                validation.ValidateIssuer = true;
                validation.ValidateAudience = true;
                validation.ClockSkew = TimeSpan.FromMinutes(1);
                validation.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
                validation.IssuerValidator = (actual, _, _) =>
                    string.Equals(actual, issuer, StringComparison.Ordinal)
                        ? actual
                        : throw new SecurityTokenInvalidIssuerException("Unexpected token issuer.");
                validation.AudienceValidator = (audiences, _, _) =>
                    audiences is not null && audiences.SequenceEqual([audience.ToString("D")], StringComparer.Ordinal);

                var previous = options.Events.OnTokenValidated;
                options.Events.OnTokenValidated = async context =>
                {
                    await previous(context);
                    if (context.Result is not null)
                    {
                        return;
                    }

                    var principal = context.Principal;
                    if (principal is null || !TryReadSubject(principal, tenantId, out _) ||
                        SingleClaim(principal, "ver") != "2.0")
                    {
                        context.Fail("Invalid External ID subject.");
                    }
                };
            });
        }
        else
        {
            // An unconfigured deployment can still report liveness. No signing keys are trusted.
            authentication.AddJwtBearer(options => options.IncludeErrorDetails = false);
        }

        services.AddAuthorizationBuilder()
            .AddPolicy(UiRead, policy => policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser().RequireAssertion(context => IsDelegatedCaller(context.User, uiClientId, "Aquarium.Read")))
            .AddPolicy(UiWrite, policy => policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser().RequireAssertion(context => IsDelegatedCaller(context.User, uiClientId, "Aquarium.Write")))
            .AddPolicy(TrackingRead, policy => policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser().RequireAssertion(context => IsDelegatedCaller(context.User, trackingClientId, "Aquarium.Read")));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserAccessor, HttpCurrentUserAccessor>();
        return services;
    }

    internal static bool TryReadSubject(ClaimsPrincipal principal, Guid tenantId, out ExternalIdentity identity)
    {
        identity = null!;
        if (!TryReadGuid(principal, "tid", out var tenant) || tenant != tenantId ||
            !TryReadGuid(principal, "oid", out var subject))
        {
            return false;
        }

        identity = new ExternalIdentity(tenant.ToString("D"), subject.ToString("D"));
        return true;
    }

    private static bool IsDelegatedCaller(ClaimsPrincipal principal, Guid expectedCaller, string requiredScope)
    {
        var tokenTypes = principal.FindAll("idtyp").ToArray();
        return expectedCaller != Guid.Empty &&
            TryReadGuid(principal, "azp", out var caller) && caller == expectedCaller &&
            (tokenTypes.Length == 0 || (tokenTypes.Length == 1 && tokenTypes[0].Value == "user")) &&
            SingleClaim(principal, "scp")?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Contains(requiredScope, StringComparer.Ordinal) == true;
    }

    private static bool TryReadGuid(ClaimsPrincipal principal, string claim, out Guid value) =>
        Guid.TryParseExact(SingleClaim(principal, claim), "D", out value) && value != Guid.Empty;

    private static string? SingleClaim(ClaimsPrincipal principal, string name)
    {
        var claims = principal.FindAll(name).Take(2).ToArray();
        return claims.Length == 1 ? claims[0].Value : null;
    }

    private static Guid RequiredGuid(IConfiguration section, string name) =>
        Guid.TryParseExact(section[name], "D", out var value) && value != Guid.Empty
            ? value
            : throw new InvalidOperationException($"ExternalIdentity:{name} must be a nonempty GUID.");
}