using ParameterPilot.Aquarium.Domain.Common;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace Aquarium.Domain.Tests.Tanks;

public sealed class TankTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 11, 5, 10, 30, 0, TimeSpan.Zero);

    private static User CreateIncompleteUser() =>
        User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-1"), FixedNow);

    private static User CreateCompletedUser(MeasurementSystem preference = MeasurementSystem.Metric)
    {
        var user = CreateIncompleteUser();
        user.SetMeasurementPreference(preference, FixedNow);
        user.ClearDomainEvents();
        return user;
    }

    [Fact]
    public void Create_IncompleteProfile_BlocksTankCreation()
    {
        var incompleteUser = CreateIncompleteUser();

        var ex = Assert.Throws<DomainException>(() =>
            Tank.Create(
                TankId.New(),
                incompleteUser,
                new TankName("Reef Display"),
                WaterType.Marine,
                new TankTimeZone("Australia/Sydney"),
                estimatedVolume: null,
                FixedNow));

        Assert.Equal("profile-incomplete", ex.Code);
    }

    [Theory]
    [InlineData(WaterType.Freshwater)]
    [InlineData(WaterType.Marine)]
    public void Create_CompletedProfile_AllowsBothWaterTypesAndNullVolume(WaterType waterType)
    {
        var owner = CreateCompletedUser();
        var tankId = TankId.New();

        var tank = Tank.Create(
            tankId,
            owner,
            new TankName("Living Room Tank"),
            waterType,
            new TankTimeZone("Australia/Sydney"),
            estimatedVolume: null,
            FixedNow);

        Assert.Equal(tankId, tank.Id);
        Assert.Equal(waterType, tank.WaterType);
        Assert.Null(tank.EstimatedVolume);
    }

    [Fact]
    public void Create_ValidNameWithSurroundingWhitespace_TrimsName()
    {
        var owner = CreateCompletedUser();

        var tank = Tank.Create(
            TankId.New(),
            owner,
            new TankName("   Office Nano Reef   "),
            WaterType.Marine,
            new TankTimeZone("Australia/Sydney"),
            estimatedVolume: null,
            FixedNow);

        Assert.Equal("Office Nano Reef", tank.Name.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TankName_Blank_ThrowsDomainException(string blankName)
    {
        var ex = Assert.Throws<DomainException>(() => new TankName(blankName));
        Assert.Equal("tank-name-required", ex.Code);
    }

    [Fact]
    public void TankName_OverMaximumLength_ThrowsDomainException()
    {
        var overlongName = new string('A', TankName.MaxLength + 1);

        var ex = Assert.Throws<DomainException>(() => new TankName(overlongName));
        Assert.Equal("tank-name-length-invalid", ex.Code);
    }

    [Theory]
    [InlineData((WaterType)0)]
    [InlineData((WaterType)42)]
    public void Create_UndefinedWaterType_ThrowsDomainException(WaterType invalidWaterType)
    {
        var owner = CreateCompletedUser();

        var ex = Assert.Throws<DomainException>(() =>
            Tank.Create(
                TankId.New(),
                owner,
                new TankName("Test Tank"),
                invalidWaterType,
                new TankTimeZone("Australia/Sydney"),
                estimatedVolume: null,
                FixedNow));

        Assert.Equal("tank-water-type-invalid", ex.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not/A_Real_Timezone")]
    [InlineData("AUS Eastern Standard Time")] // Windows-only ID
    [InlineData("Pacific Standard Time")]     // Windows-only ID
    public void TankTimeZone_InvalidOrWindowsOnlyId_ThrowsDomainException(string invalidTimeZone)
    {
        var ex = Assert.Throws<DomainException>(() => new TankTimeZone(invalidTimeZone));
        Assert.Contains(ex.Code, new[] { "tank-timezone-required", "tank-timezone-invalid" });
    }

    [Theory]
    [InlineData(0.000001)]
    [InlineData(1_000_000)]
    public void WaterVolume_AtAcceptedBoundaries_Succeeds(decimal validAmount)
    {
        var volume = new WaterVolume(validAmount, VolumeUnit.Litres);

        Assert.Equal(validAmount, volume.Amount);
        Assert.Equal(VolumeUnit.Litres, volume.Unit);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10.5)]
    [InlineData(0.0000001)]
    [InlineData(1.2345678)]
    [InlineData(1_000_000.01)]
    public void WaterVolume_OutsideValidRangeOrPrecision_ThrowsDomainException(decimal invalidAmount)
    {
        var ex = Assert.Throws<DomainException>(() => new WaterVolume(invalidAmount, VolumeUnit.Litres));
        Assert.Equal("tank-volume-out-of-range", ex.Code);
    }

    [Theory]
    [InlineData((VolumeUnit)0)]
    [InlineData((VolumeUnit)99)]
    public void WaterVolume_UndefinedUnit_ThrowsDomainException(VolumeUnit invalidUnit)
    {
        var ex = Assert.Throws<DomainException>(() => new WaterVolume(100m, invalidUnit));
        Assert.Equal("tank-volume-unit-invalid", ex.Code);
    }

    [Fact]
    public void Create_RecordsIdentifiersAndUtcTimestamp_AndPreservesVolumeAcrossPreferenceChanges()
    {
        var owner = CreateCompletedUser(MeasurementSystem.Metric);
        var expectedTankId = TankId.New();
        var localOffsetTime = new DateTimeOffset(2026, 11, 5, 21, 30, 0, TimeSpan.FromHours(11)); // 10:30 UTC
        var initialVolume = new WaterVolume(250.5m, VolumeUnit.Litres);

        var tank = Tank.Create(
            expectedTankId,
            owner,
            new TankName("Main Display"),
            WaterType.Marine,
            new TankTimeZone("Australia/Sydney"),
            initialVolume,
            localOffsetTime);

        Assert.Equal(expectedTankId, tank.Id);
        Assert.Equal(owner.Id, tank.OwnerUserId);
        Assert.Equal(TimeSpan.Zero, tank.CreatedAtUtc.Offset);
        Assert.Equal(localOffsetTime.ToUniversalTime(), tank.CreatedAtUtc);

        // Repeatedly switch owner measurement preferences
        owner.SetMeasurementPreference(MeasurementSystem.UsCustomary, FixedNow.AddMinutes(10));
        owner.SetMeasurementPreference(MeasurementSystem.UkImperial, FixedNow.AddMinutes(20));
        owner.SetMeasurementPreference(MeasurementSystem.Metric, FixedNow.AddMinutes(30));

        // Stored quantity and unit remain untouched without drift
        Assert.NotNull(tank.EstimatedVolume);
        Assert.Equal(250.5m, tank.EstimatedVolume.Amount);
        Assert.Equal(VolumeUnit.Litres, tank.EstimatedVolume.Unit);
    }
}