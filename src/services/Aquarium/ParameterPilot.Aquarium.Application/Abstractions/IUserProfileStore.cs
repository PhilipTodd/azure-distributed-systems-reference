using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Abstractions;

public interface IUserProfileStore
{
    Task<User?> LoadAsync(UserId userId, CancellationToken cancellationToken = default);
    Task SaveAsync(User user, CancellationToken cancellationToken = default);
}