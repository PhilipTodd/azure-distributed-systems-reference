using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Common;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Tests.Fakes;

public sealed class FakeUserProfileStore : IUserProfileStore
{
    private readonly Dictionary<UserId, User> _users = [];

    public int SaveCallCount { get; private set; }
    public User? LastSavedUser { get; private set; }

    public void Seed(User user) => _users[user.Id] = user;

    public Task<User?> LoadAsync(UserId userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.GetValueOrDefault(userId));

    public Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        SaveCallCount++;
        LastSavedUser = user;
        _users[user.Id] = user;
        return Task.CompletedTask;
    }
}

public sealed class FakeTankStore : ITankStore
{
    private sealed record IdempotencyEntry(
        TankCreationRequestFingerprint Fingerprint,
        Tank Tank);

    private readonly Dictionary<TankId, Tank> _tanks = [];
    private readonly Dictionary<(UserId OwnerId, string Key), IdempotencyEntry> _idempotencyRecords = [];
    private readonly List<IDomainEvent> _committedOutboxEvents = [];

    public int CreateCallCount { get; private set; }
    public int CommittedWriteCount { get; private set; }
    public Tank? LastCandidateTank { get; private set; }
    public IReadOnlyList<IDomainEvent> LastCandidateEvents { get; private set; } = [];

    public IReadOnlyDictionary<TankId, Tank> Tanks => _tanks;
    public IReadOnlyList<IDomainEvent> CommittedOutboxEvents => _committedOutboxEvents;

    public Task<CreateTankStorageOutcome> CreateAsync(
        Tank candidateTank,
        IdempotencyKey idempotencyKey,
        TankCreationRequestFingerprint fingerprint,
        CancellationToken cancellationToken = default)
    {
        CreateCallCount++;
        LastCandidateTank = candidateTank;
        LastCandidateEvents = candidateTank.DomainEvents.ToList();

        var scopeKey = (candidateTank.OwnerUserId, idempotencyKey.Value);

        if (_idempotencyRecords.TryGetValue(scopeKey, out var existing))
        {
            if (existing.Fingerprint == fingerprint)
            {
                return Task.FromResult<CreateTankStorageOutcome>(
                    new CreateTankStorageOutcome.Replayed(existing.Tank));
            }

            return Task.FromResult<CreateTankStorageOutcome>(
                new CreateTankStorageOutcome.Conflict());
        }

        // Atomic commit simulation: tank + outbox + idempotency record
        CommittedWriteCount++;
        _tanks[candidateTank.Id] = candidateTank;
        _committedOutboxEvents.AddRange(candidateTank.DomainEvents);
        candidateTank.ClearDomainEvents();
        _idempotencyRecords[scopeKey] = new IdempotencyEntry(fingerprint, candidateTank);

        return Task.FromResult<CreateTankStorageOutcome>(
            new CreateTankStorageOutcome.Created(candidateTank));
    }

    public Task<Tank?> FindOwnedByIdAsync(
        TankId tankId,
        UserId ownerUserId,
        CancellationToken cancellationToken = default)
    {
        if (_tanks.TryGetValue(tankId, out var tank) && tank.OwnerUserId == ownerUserId)
        {
            return Task.FromResult<Tank?>(tank);
        }

        return Task.FromResult<Tank?>(null);
    }
}

public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow.ToUniversalTime();

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);

    public override DateTimeOffset GetUtcNow() => _utcNow;
}