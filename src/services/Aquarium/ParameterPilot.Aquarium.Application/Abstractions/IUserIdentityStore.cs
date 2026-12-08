using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Abstractions;

public interface IUserIdentityStore
{
    Task<UserId?> FindUserIdAsync(ExternalIdentity identity, CancellationToken cancellationToken = default);
}