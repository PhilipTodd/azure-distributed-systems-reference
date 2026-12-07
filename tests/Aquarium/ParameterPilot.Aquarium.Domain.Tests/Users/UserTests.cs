using ParameterPilot.Aquarium.Domain.Common;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace ParameterPilot.Aquarium.Domain.Tests.Users;

public sealed class UserTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 11, 5, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Register_NewProfile_HasNoPreferenceAndIsIncomplete()
    {
        var userId = UserId.New();
        var identity = new ExternalIdentity("tenant-guid-123", "object-guid-456");

        var user = User.Register(userId, identity, FixedNow);

        Assert.Equal(userId, user.Id);
        Assert.Equal(identity, user.ExternalIdentity);
        Assert.Null(user.MeasurementPreference);
        Assert.False(user.IsProfileComplete);
        Assert.Equal(FixedNow, user.CreatedAtUtc);
        Assert.Equal(FixedNow, user.UpdatedAtUtc);
    }

    [Theory]
    [InlineData(MeasurementSystem.Metric)]
    [InlineData(MeasurementSystem.UsCustomary)]
    [InlineData(MeasurementSystem.UkImperial)]
    public void SetMeasurementPreference_EachValidChoice_CompletesProfile(MeasurementSystem preference)
    {
        var user = User.Register(UserId.New(), new ExternalIdentity("tid", "oid"), FixedNow);
        var updatedAt = FixedNow.AddMinutes(5);

        user.SetMeasurementPreference(preference, updatedAt);

        Assert.True(user.IsProfileComplete);
        Assert.Equal(preference, user.MeasurementPreference);
        Assert.Equal(updatedAt, user.UpdatedAtUtc);
    }

    [Theory]
    [InlineData((MeasurementSystem)0)]
    [InlineData((MeasurementSystem)99)]
    public void SetMeasurementPreference_UndefinedChoice_ThrowsDomainException(MeasurementSystem invalidPreference)
    {
        var user = User.Register(UserId.New(), new ExternalIdentity("tid", "oid"), FixedNow);

        var ex = Assert.Throws<DomainException>(() =>
            user.SetMeasurementPreference(invalidPreference, FixedNow.AddMinutes(1)));

        Assert.Equal("measurement-preference-invalid", ex.Code);
        Assert.False(user.IsProfileComplete);
        Assert.Null(user.MeasurementPreference);
    }
}
