using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Abstractions;

/// <summary>
/// Resolves the validated Entra External ID (tid + oid) to the internal Aquarium user ID.
/// Fails closed if the actor context is missing or unmapped (ADR-009).
/// </summary>
public interface ICurrentUserAccessor
{
    Task<UserId> GetRequiredUserIdAsync(CancellationToken cancellationToken = default);
}