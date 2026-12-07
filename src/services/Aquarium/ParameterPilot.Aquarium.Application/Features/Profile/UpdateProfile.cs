using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Features.Profile;

public sealed record UpdateProfileCommand(
    UserId UserId,
    MeasurementSystem MeasurementPreference);

public sealed record UpdateProfileResult(
    Guid UserId,
    bool IsComplete,
    MeasurementSystem MeasurementPreference,
    int Revision);

public sealed class UpdateProfileHandler(
    IUserProfileStore userProfileStore,
    TimeProvider timeProvider)
{
    public async Task<UpdateProfileResult> HandleAsync(
        UpdateProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await userProfileStore.LoadAsync(command.UserId, cancellationToken)
            ?? throw new CurrentUserNotFoundException($"Authenticated user '{command.UserId}' was not found.");

        var utcNow = timeProvider.GetUtcNow();

        user.SetMeasurementPreference(command.MeasurementPreference, utcNow);

        await userProfileStore.SaveAsync(user, cancellationToken);

        return new UpdateProfileResult(
            user.Id.Value,
            user.IsProfileComplete,
            user.MeasurementPreference!.Value,
            user.Revision);
    }
}