using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public sealed class SqlUserProfileStore(AquariumDbContext db) : IUserProfileStore
{
    public Task<User?> LoadAsync(UserId userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    public async Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        if (db.Entry(user).State == EntityState.Detached)
        {
            throw new InvalidOperationException("Load the profile through this store before saving it.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}