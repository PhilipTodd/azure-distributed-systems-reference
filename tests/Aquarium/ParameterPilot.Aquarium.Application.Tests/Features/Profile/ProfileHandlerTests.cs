using ParameterPilot.Aquarium.Application.Features.Profile;
using ParameterPilot.Aquarium.Application.Tests.Fakes;
using ParameterPilot.Aquarium.Domain.Users;
using Xunit;

namespace ParameterPilot.Aquarium.Application.Tests.Features.Profile;

public sealed class ProfileHandlerTests
{
    private static readonly DateTimeOffset InitialNow = new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetProfile_IncompleteProfile_CanBeReadWithNullPreference()
    {
        var profileStore = new FakeUserProfileStore();
        var user = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-1"), InitialNow);
        profileStore.Seed(user);

        var handler = new GetProfileHandler(profileStore);

        var result = await handler.HandleAsync(new GetProfileQuery(user.Id));

        Assert.Equal(user.Id.Value, result.UserId);
        Assert.False(result.IsComplete);
        Assert.Null(result.MeasurementPreference);
    }

    [Theory]
    [InlineData(MeasurementSystem.Metric)]
    [InlineData(MeasurementSystem.UsCustomary)]
    [InlineData(MeasurementSystem.UkImperial)]
    public async Task UpdateProfile_ValidPreference_SavesCurrentUserAndReturnsCompletedProfile(
        MeasurementSystem preference)
    {
        var clock = new FixedTimeProvider(InitialNow);
        var profileStore = new FakeUserProfileStore();
        var user = User.Register(UserId.New(), new ExternalIdentity("tid-1", "oid-1"), InitialNow);
        user.ClearDomainEvents();
        profileStore.Seed(user);

        clock.Advance(TimeSpan.FromMinutes(3));
        var handler = new UpdateProfileHandler(profileStore, clock);

        var result = await handler.HandleAsync(new UpdateProfileCommand(user.Id, preference));

        Assert.True(result.IsComplete);
        Assert.Equal(preference, result.MeasurementPreference);
        Assert.Equal(1, profileStore.SaveCallCount);
        Assert.NotNull(profileStore.LastSavedUser);
        Assert.Equal(user.Id, profileStore.LastSavedUser.Id);
        Assert.True(profileStore.LastSavedUser.IsProfileComplete);
        Assert.Equal(preference, profileStore.LastSavedUser.MeasurementPreference);
        Assert.Equal(InitialNow.AddMinutes(3), profileStore.LastSavedUser.UpdatedAtUtc);
    }
}