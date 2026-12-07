using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Application.Features.Tanks;
using ParameterPilot.Aquarium.Application.Tests.Fakes;
using ParameterPilot.Aquarium.Domain.Common;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace ParameterPilot.Aquarium.Application.Tests.Features.Tanks;

public sealed class CreateTankHandlerTests
{
    private static readonly DateTimeOffset InitialNow = new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

    private static (FakeUserProfileStore ProfileStore, FakeTankStore TankStore, FixedTimeProvider Clock, User Owner) SetupCompletedOwner()
    {
        var clock = new FixedTimeProvider(InitialNow);
        var profileStore = new FakeUserProfileStore();
        var tankStore = new FakeTankStore();

        var owner = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-1"), InitialNow);
        owner.SetMeasurementPreference(MeasurementSystem.Metric, InitialNow);
        owner.ClearDomainEvents();
        profileStore.Seed(owner);

        return (profileStore, tankStore, clock, owner);
    }

    [Fact]
    public async Task HandleAsync_ValidRequest_CreatesTankCommitsOutboxAndReturnsCreated()
    {
        var (profileStore, tankStore, clock, owner) = SetupCompletedOwner();
        var handler = new CreateTankHandler(profileStore, tankStore, clock);
        var key = new IdempotencyKey("idem-key-0000000001");

        var command = new CreateTankCommand(
            owner.Id,
            key,
            "  Reef System  ",
            WaterType.Marine,
            "Australia/Sydney",
            new CreateTankVolumeInput(650m, VolumeUnit.Litres));

        var result = await handler.HandleAsync(command);

        Assert.False(result.IsReplay);
        Assert.Equal("Reef System", result.Tank.Name);
        Assert.Equal(WaterType.Marine, result.Tank.WaterType);
        Assert.Equal("Australia/Sydney", result.Tank.TimeZone);
        Assert.NotNull(result.Tank.EstimatedVolume);
        Assert.Equal(650m, result.Tank.EstimatedVolume.Amount);
        Assert.Equal(VolumeUnit.Litres, result.Tank.EstimatedVolume.Unit);
        Assert.Equal(InitialNow, result.Tank.CreatedAtUtc);
        Assert.Single(tankStore.Tanks);
        Assert.Single(tankStore.CommittedOutboxEvents, e => e is TankCreated);
    }

    [Fact]
    public async Task HandleAsync_IdenticalRetryWithSameIdempotencyKey_ReturnsReplayedOriginalTankWithoutDuplicateOutbox()
    {
        var (profileStore, tankStore, clock, owner) = SetupCompletedOwner();
        var handler = new CreateTankHandler(profileStore, tankStore, clock);
        var key = new IdempotencyKey("idem-key-0000000002");

        var firstCommand = new CreateTankCommand(
            owner.Id,
            key,
            "Main Display",
            WaterType.Marine,
            "Australia/Sydney",
            new CreateTankVolumeInput(300m, VolumeUnit.Litres));

        var firstResult = await handler.HandleAsync(firstCommand);

        clock.Advance(TimeSpan.FromMinutes(2));

        // Equivalent payload (e.g. surrounding whitespace normalizes to identical TankName)
        var retryCommand = new CreateTankCommand(
            owner.Id,
            key,
            "  Main Display  ",
            WaterType.Marine,
            "Australia/Sydney",
            new CreateTankVolumeInput(300m, VolumeUnit.Litres));

        var replayResult = await handler.HandleAsync(retryCommand);

        Assert.True(replayResult.IsReplay);
        Assert.Equal(firstResult.Tank.Id, replayResult.Tank.Id);
        Assert.Equal(firstResult.Tank.CreatedAtUtc, replayResult.Tank.CreatedAtUtc);
        Assert.Single(tankStore.Tanks);
        Assert.Single(tankStore.CommittedOutboxEvents);
        Assert.Equal(2, tankStore.CreateCallCount);
        Assert.Equal(1, tankStore.CommittedWriteCount);
    }

    [Fact]
    public async Task HandleAsync_SameIdempotencyKeyWithDifferentPayload_ThrowsIdempotencyConflictException()
    {
        var (profileStore, tankStore, clock, owner) = SetupCompletedOwner();
        var handler = new CreateTankHandler(profileStore, tankStore, clock);
        var key = new IdempotencyKey("idem-key-0000000003");

        await handler.HandleAsync(new CreateTankCommand(
            owner.Id,
            key,
            "Tank Alpha",
            WaterType.Marine,
            "Australia/Sydney",
            null));

        var conflictingCommand = new CreateTankCommand(
            owner.Id,
            key,
            "Tank Beta",
            WaterType.Marine,
            "Australia/Sydney",
            null);

        var ex = await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            handler.HandleAsync(conflictingCommand));

        Assert.Equal("idempotency-key-conflict", ex.Code);
        Assert.Single(tankStore.Tanks);
    }

    [Fact]
    public async Task HandleAsync_SameIdempotencyKeyAcrossDifferentUsers_IsScopedPerOwner()
    {
        var (profileStore, tankStore, clock, ownerA) = SetupCompletedOwner();

        var ownerB = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-2"), InitialNow);
        ownerB.SetMeasurementPreference(MeasurementSystem.UsCustomary, InitialNow);
        ownerB.ClearDomainEvents();
        profileStore.Seed(ownerB);

        var handler = new CreateTankHandler(profileStore, tankStore, clock);
        var sharedKey = new IdempotencyKey("idem-key-shared-0001");

        var resultA = await handler.HandleAsync(new CreateTankCommand(
            ownerA.Id,
            sharedKey,
            "Tank One",
            WaterType.Freshwater,
            "Australia/Sydney",
            null));

        var resultB = await handler.HandleAsync(new CreateTankCommand(
            ownerB.Id,
            sharedKey,
            "Tank Two",
            WaterType.Marine,
            "America/New_York",
            null));

        Assert.False(resultA.IsReplay);
        Assert.False(resultB.IsReplay);
        Assert.NotEqual(resultA.Tank.Id, resultB.Tank.Id);
        Assert.Equal(2, tankStore.Tanks.Count);
    }

    [Fact]
    public async Task HandleAsync_IneligibleIncompleteUser_BlocksBeforeReturningReplay()
    {
        var clock = new FixedTimeProvider(InitialNow);
        var profileStore = new FakeUserProfileStore();
        var tankStore = new FakeTankStore();

        var incompleteUser = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-3"), InitialNow);
        profileStore.Seed(incompleteUser);

        // Pre-populate an idempotency record in the fake store for this user
        var completedCopy = User.Register(incompleteUser.Id, incompleteUser.ExternalIdentity, InitialNow);
        completedCopy.SetMeasurementPreference(MeasurementSystem.Metric, InitialNow);
        var existingTank = Tank.Create(
            TankId.New(),
            completedCopy,
            new TankName("Existing Tank"),
            WaterType.Marine,
            new TankTimeZone("Australia/Sydney"),
            null,
            InitialNow);
        var key = new IdempotencyKey("idem-key-0000000004");
        await tankStore.CreateAsync(
            existingTank,
            key,
            new TankCreationRequestFingerprint("Existing Tank", WaterType.Marine, "Australia/Sydney", null, null));

        var handler = new CreateTankHandler(profileStore, tankStore, clock);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            handler.HandleAsync(new CreateTankCommand(
                incompleteUser.Id,
                key,
                "Existing Tank",
                WaterType.Marine,
                "Australia/Sydney",
                null)));

        Assert.Equal("profile-incomplete", ex.Code);
    }

    [Fact]
    public async Task HandleAsync_IncompleteProfile_BlocksCreationWithZeroStorageCalls()
    {
        var clock = new FixedTimeProvider(InitialNow);
        var profileStore = new FakeUserProfileStore();
        var tankStore = new FakeTankStore();

        var incompleteUser = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-incomplete"), InitialNow);
        profileStore.Seed(incompleteUser);

        var handler = new CreateTankHandler(profileStore, tankStore, clock);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            handler.HandleAsync(new CreateTankCommand(
                incompleteUser.Id,
                new IdempotencyKey("idem-key-incomplete-1"),
                "Blocked Tank",
                WaterType.Freshwater,
                "Australia/Sydney",
                new CreateTankVolumeInput(100m, VolumeUnit.Litres))));

        Assert.Equal("profile-incomplete", ex.Code);
        Assert.Equal(0, tankStore.CreateCallCount);
        Assert.Equal(0, tankStore.CommittedWriteCount);
        Assert.Empty(tankStore.Tanks);
        Assert.Empty(tankStore.CommittedOutboxEvents);
    }

    [Fact]
    public async Task HandleAsync_ValidRequest_MakesOneStorageCallWithOwnerOriginalVolumeAndTankCreatedEvent()
    {
        var (profileStore, tankStore, clock, owner) = SetupCompletedOwner();
        var handler = new CreateTankHandler(profileStore, tankStore, clock);

        var result = await handler.HandleAsync(new CreateTankCommand(
            owner.Id,
            new IdempotencyKey("idem-key-valid-00001"),
            "Main Reef",
            WaterType.Marine,
            "Australia/Sydney",
            new CreateTankVolumeInput(175.25m, VolumeUnit.UsGallons)));

        Assert.False(result.IsReplay);
        Assert.Equal(1, tankStore.CreateCallCount);
        Assert.Equal(1, tankStore.CommittedWriteCount);

        Assert.NotNull(tankStore.LastCandidateTank);
        Assert.Equal(owner.Id, tankStore.LastCandidateTank.OwnerUserId);
        Assert.NotNull(tankStore.LastCandidateTank.EstimatedVolume);
        Assert.Equal(175.25m, tankStore.LastCandidateTank.EstimatedVolume.Amount);
        Assert.Equal(VolumeUnit.UsGallons, tankStore.LastCandidateTank.EstimatedVolume.Unit);

        var createdEvent = Assert.Single(tankStore.LastCandidateEvents.OfType<TankCreated>());
        Assert.Equal(tankStore.LastCandidateTank.Id, createdEvent.TankId);
        Assert.Equal(owner.Id, createdEvent.OwnerUserId);
        Assert.Equal(175.25m, createdEvent.VolumeAmount);
        Assert.Equal(VolumeUnit.UsGallons, createdEvent.VolumeUnit);
    }
}