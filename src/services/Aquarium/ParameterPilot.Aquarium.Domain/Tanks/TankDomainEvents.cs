using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

public sealed record TankCreated(
    TankId TankId,
    UserId OwnerUserId,
    string Name,
    WaterType WaterType,
    string TimeZone,
    decimal? VolumeAmount,
    VolumeUnit? VolumeUnit,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record TankProfileUpdated(
    TankId TankId,
    UserId ActorUserId,
    int Revision,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record TankParameterDefinitionsUpdated(
    TankId TankId,
    UserId ActorUserId,
    IReadOnlyCollection<Guid> SelectedParameterDefinitionIds,
    int Revision,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;