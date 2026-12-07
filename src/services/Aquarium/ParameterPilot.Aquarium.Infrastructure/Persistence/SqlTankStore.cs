using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public sealed class SqlTankStore(AquariumDbContext db) : ITankStore
{
    public Task<Tank?> FindOwnedByIdAsync(
        TankId tankId, UserId ownerUserId, CancellationToken cancellationToken = default) =>
        db.Set<Tank>().AsNoTracking().Include(tank => tank.AccessGrants)
            .SingleOrDefaultAsync(tank => tank.Id == tankId && tank.OwnerUserId == ownerUserId, cancellationToken);

    public async Task<CreateTankStorageOutcome> CreateAsync(
        Tank candidateTank,
        IdempotencyKey idempotencyKey,
        TankCreationRequestFingerprint fingerprint,
        CancellationToken cancellationToken = default)
    {
        var ownerId = candidateTank.OwnerUserId;
        var key = Encoding.Unicode.GetBytes(idempotencyKey.Value);
        var existing = await FindCreationAsync(ownerId, key, cancellationToken);
        if (existing is not null)
        {
            return await ResolveAsync(existing, fingerprint, cancellationToken);
        }

        var created = candidateTank.DomainEvents.OfType<TankCreated>().Single();
        var outbox = new OutboxMessage(Guid.NewGuid(), nameof(TankCreated), JsonSerializer.Serialize(created),
            created.OccurredAtUtc);
        var record = new TankCreationRecord(ownerId, key, candidateTank.Id,
            JsonSerializer.Serialize(fingerprint), candidateTank.CreatedAtUtc);

        db.Add(candidateTank);
        db.Add(outbox);
        db.Add(record);
        try
        {
            // SQL Server's EF provider wraps this multi-statement save in a transaction.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.Entry(record).State = EntityState.Detached;
            db.Entry(outbox).State = EntityState.Detached;
            foreach (var grant in candidateTank.AccessGrants.ToArray())
            {
                db.Entry(grant).State = EntityState.Detached;
            }

            db.Entry(candidateTank).State = EntityState.Detached;
            existing = await FindCreationAsync(ownerId, key, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return await ResolveAsync(existing, fingerprint, cancellationToken);
        }

        candidateTank.ClearDomainEvents();
        return new CreateTankStorageOutcome.Created(candidateTank);
    }

    private Task<TankCreationRecord?> FindCreationAsync(
        UserId ownerId, byte[] key, CancellationToken cancellationToken) =>
        db.Set<TankCreationRecord>().AsNoTracking()
            .SingleOrDefaultAsync(record => record.OwnerId == ownerId && record.Key == key, cancellationToken);

    private async Task<CreateTankStorageOutcome> ResolveAsync(
        TankCreationRecord existing, TankCreationRequestFingerprint fingerprint, CancellationToken cancellationToken)
    {
        var original = JsonSerializer.Deserialize<TankCreationRequestFingerprint>(existing.Fingerprint)
            ?? throw new InvalidOperationException("The stored creation snapshot is missing.");
        if (original != fingerprint)
        {
            return new CreateTankStorageOutcome.Conflict();
        }

        var owner = await db.Set<User>().AsNoTracking().SingleAsync(
            user => user.Id == existing.OwnerId, cancellationToken);
        var volume = original.VolumeAmount is decimal amount && original.VolumeUnit is VolumeUnit unit
            ? new WaterVolume(amount, unit)
            : null;
        var tank = Tank.Create(existing.TankId, owner, new TankName(original.NormalizedName), original.WaterType,
            new TankTimeZone(original.TimeZone), volume, existing.CreatedAtUtc);
        tank.ClearDomainEvents();
        return new CreateTankStorageOutcome.Replayed(tank);
    }
}