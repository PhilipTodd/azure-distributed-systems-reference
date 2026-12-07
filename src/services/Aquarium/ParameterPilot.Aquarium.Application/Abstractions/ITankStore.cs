using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Abstractions;

public sealed record TankCreationRequestFingerprint(
    string NormalizedName,
    WaterType WaterType,
    string TimeZone,
    decimal? VolumeAmount,
    VolumeUnit? VolumeUnit);

public abstract record CreateTankStorageOutcome
{
    private CreateTankStorageOutcome() { }

    public sealed record Created(Tank Tank) : CreateTankStorageOutcome;
    public sealed record Replayed(Tank Tank) : CreateTankStorageOutcome;
    public sealed record Conflict : CreateTankStorageOutcome;
}

public interface ITankStore
{
    /// <summary>
    /// Atomically persists the new Tank aggregate, its TankCreated outbox record,
    /// and the scoped idempotency record, or returns an identical replay / payload conflict outcome.
    /// </summary>
    Task<CreateTankStorageOutcome> CreateAsync(
        Tank candidateTank,
        IdempotencyKey idempotencyKey,
        TankCreationRequestFingerprint fingerprint,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Owner-scoped read: returns null both when the tank does not exist and when owned by another user.
    /// </summary>
    Task<Tank?> FindOwnedByIdAsync(
        TankId tankId,
        UserId ownerUserId,
        CancellationToken cancellationToken = default);
}