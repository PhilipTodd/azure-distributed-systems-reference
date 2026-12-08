using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Api.Auth;

internal sealed class HttpCurrentUserAccessor(
    IHttpContextAccessor httpContextAccessor,
    IConfiguration configuration,
    IUserIdentityStore identities) : ICurrentUserAccessor
{
    public async Task<UserId> GetRequiredUserIdAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is not null &&
            Guid.TryParse(configuration[$"{AquariumAuthentication.SectionName}:TenantId"], out var tenantId))
        {
            var authentication = await httpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            if (authentication.Succeeded && authentication.Principal is { } principal &&
                AquariumAuthentication.TryReadSubject(principal, tenantId, out var identity) &&
                await identities.FindUserIdAsync(identity, cancellationToken) is { } userId)
            {
                return userId;
            }
        }

        throw new CurrentUserNotFoundException("The authenticated Aquarium user is unavailable.");
    }
}