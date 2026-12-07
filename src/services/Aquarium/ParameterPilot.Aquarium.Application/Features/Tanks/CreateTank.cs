using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Features.Tanks;

public sealed record CreateTankVolumeInput(decimal Amount, VolumeUnit Unit);

public sealed record CreateTankCommand(
    UserId OwnerUserId,
    IdempotencyKey IdempotencyKey,
    string Name,
    WaterType WaterType,
    string TimeZone,
    CreateTankVolumeInput? EstimatedVolume);

public sealed record TankVolumeResult(decimal Amount, VolumeUnit Unit);

public sealed record TankResult(
    Guid Id,
    string Name,
    WaterType WaterType,
    string TimeZone,
    TankVolumeResult? EstimatedVolume,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    int Revision);

public sealed record CreateTankResult(
    TankResult Tank,
    bool IsReplay);

public sealed class CreateTankHandler(
    IUserProfileStore userProfileStore,
    ITankStore tankStore,
    TimeProvider timeProvider)
{
    public async Task<CreateTankResult> HandleAsync(
        CreateTankCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var owner = await userProfileStore.LoadAsync(command.OwnerUserId, cancellationToken)
            ?? throw new CurrentUserNotFoundException($"Authenticated user '{command.OwnerUserId}' was not found.");

        // Check current user's eligibility BEFORE building candidate or returning any replay
        owner.EnsureCanCreateTank();

        var tankName = new TankName(command.Name);
        var tankTimeZone = new TankTimeZone(command.TimeZone);
        var volume = command.EstimatedVolume is { } v
            ? new WaterVolume(v.Amount, v.Unit)
            : null;

        var utcNow = timeProvider.GetUtcNow();

        var candidateTank = Tank.Create(
            TankId.New(),
            owner,
            tankName,
            command.WaterType,
            tankTimeZone,
            volume,
            utcNow);

        var fingerprint = new TankCreationRequestFingerprint(
            tankName.Value,
            command.WaterType,
            tankTimeZone.IanaId,
            volume?.Amount,
            volume?.Unit);

        var outcome = await tankStore.CreateAsync(
            candidateTank,
            command.IdempotencyKey,
            fingerprint,
            cancellationToken);

        return outcome switch
        {
            CreateTankStorageOutcome.Created created => new CreateTankResult(ToResult(created.Tank), IsReplay: false),
            CreateTankStorageOutcome.Replayed replayed => new CreateTankResult(ToResult(replayed.Tank), IsReplay: true),
            CreateTankStorageOutcome.Conflict => throw new IdempotencyConflictException(
                "idempotency-key-conflict",
                "The Idempotency-Key has already been used with a different tank creation payload."),
            _ => throw new InvalidOperationException($"Unexpected tank creation storage outcome: {outcome.GetType().Name}")
        };
    }

    internal static TankResult ToResult(Tank tank) =>
        new(
            tank.Id.Value,
            tank.Name.Value,
            tank.WaterType,
            tank.TimeZone.IanaId,
            tank.EstimatedVolume is { } vol
                ? new TankVolumeResult(vol.Amount, vol.Unit)
                : null,
            tank.CreatedAtUtc,
            tank.UpdatedAtUtc,
            tank.Revision);
}