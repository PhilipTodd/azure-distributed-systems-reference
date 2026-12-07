using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Application.Features.Tanks;
using ParameterPilot.Aquarium.Application.Tests.Fakes;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace ParameterPilot.Aquarium.Application.Tests.Features.Tanks;

public sealed class GetTankHandlerTests
{
    private static readonly DateTimeOffset InitialNow = new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

    private static (FakeTankStore TankStore, User Owner, Tank Tank) SeedOwnedTank()
    {
        var tankStore = new FakeTankStore();
        var owner = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-owner"), InitialNow);
        owner.SetMeasurementPreference(MeasurementSystem.UsCustomary, InitialNow);
        owner.ClearDomainEvents();

        var tank = Tank.Create(
            TankId.New(),
            owner,
            new TankName("Frag System"),
            WaterType.Marine,
            new TankTimeZone("Australia/Sydney"),
            new WaterVolume(45.5m, VolumeUnit.UsGallons),
            InitialNow);

        tankStore.CreateAsync(
            tank,
            new IdempotencyKey("seed-key-0000000001"),
            new TankCreationRequestFingerprint("Frag System", WaterType.Marine, "Australia/Sydney", 45.5m, VolumeUnit.UsGallons));

        return (tankStore, owner, tank);
    }

    [Fact]
    public async Task HandleAsync_OwnerReadsOwnTank_ReturnsTankWithOriginalVolume()
    {
        var (tankStore, owner, tank) = SeedOwnedTank();
        var handler = new GetTankHandler(tankStore);

        var result = await handler.HandleAsync(new GetTankQuery(owner.Id, tank.Id.Value));

        Assert.Equal(tank.Id.Value, result.Id);
        Assert.Equal("Frag System", result.Name);
        Assert.Equal(WaterType.Marine, result.WaterType);
        Assert.Equal("Australia/Sydney", result.TimeZone);
        Assert.NotNull(result.EstimatedVolume);
        Assert.Equal(45.5m, result.EstimatedVolume.Amount);
        Assert.Equal(VolumeUnit.UsGallons, result.EstimatedVolume.Unit);
    }

    [Fact]
    public async Task HandleAsync_DifferentOwnerAndMissingTank_ProduceIdenticalUnavailableOutcome()
    {
        var (tankStore, _, existingTank) = SeedOwnedTank();
        var otherUserId = UserId.New();
        var missingTankId = Guid.NewGuid();
        var handler = new GetTankHandler(tankStore);

        var foreignOwnerException = await Assert.ThrowsAsync<ResourceUnavailableException>(() =>
            handler.HandleAsync(new GetTankQuery(otherUserId, existingTank.Id.Value)));

        var missingTankException = await Assert.ThrowsAsync<ResourceUnavailableException>(() =>
            handler.HandleAsync(new GetTankQuery(otherUserId, missingTankId)));

        Assert.Equal("tank-not-found", foreignOwnerException.Code);
        Assert.Equal(missingTankException.Code, foreignOwnerException.Code);
        Assert.Equal(missingTankException.Message, foreignOwnerException.Message);
    }
}