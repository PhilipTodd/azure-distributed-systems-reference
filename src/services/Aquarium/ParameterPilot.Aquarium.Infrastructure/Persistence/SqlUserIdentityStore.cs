using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public sealed class SqlUserIdentityStore(AquariumDbContext db) : IUserIdentityStore
{
    public Task<UserId?> FindUserIdAsync(ExternalIdentity identity, CancellationToken cancellationToken = default) =>
        db.Set<User>()
            .Where(user => user.ExternalIdentity.TenantId == identity.TenantId &&
                user.ExternalIdentity.ObjectId == identity.ObjectId)
            .Select(user => (UserId?)user.Id)
            .SingleOrDefaultAsync(cancellationToken);
}