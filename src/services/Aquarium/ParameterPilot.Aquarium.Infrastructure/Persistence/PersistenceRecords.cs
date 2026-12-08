using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

internal sealed class UserIdConverter() : ValueConverter<UserId, Guid>(id => id.Value, value => new UserId(value));
internal sealed class TankIdConverter() : ValueConverter<TankId, Guid>(id => id.Value, value => new TankId(value));

internal sealed record TankCreationRecord(
    UserId OwnerId, byte[] Key, TankId TankId, string Fingerprint, DateTimeOffset CreatedAtUtc);

internal sealed record OutboxMessage(Guid Id, string Type, string Payload, DateTimeOffset OccurredAtUtc)
{
    public Guid? LeaseId { get; init; }
    public DateTimeOffset? LeaseUntilUtc { get; init; }
    public DateTimeOffset? NextAttemptAtUtc { get; init; }
    public DateTimeOffset? PublishedAtUtc { get; init; }
    public DateTimeOffset? QuarantinedAtUtc { get; init; }
    public int AttemptCount { get; init; }
    public string? LastFailureCode { get; init; }
}