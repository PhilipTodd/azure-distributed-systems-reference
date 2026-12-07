using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Features.Profile;

public sealed record GetProfileQuery(UserId UserId);

public sealed record GetProfileResult(
    Guid UserId,
    bool IsComplete,
    MeasurementSystem? MeasurementPreference,
    int Revision);

public sealed class GetProfileHandler(IUserProfileStore userProfileStore)
{
    public async Task<GetProfileResult> HandleAsync(
        GetProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var user = await userProfileStore.LoadAsync(query.UserId, cancellationToken)
            ?? throw new CurrentUserNotFoundException($"Authenticated user '{query.UserId}' was not found.");

        return new GetProfileResult(
            user.Id.Value,
            user.IsProfileComplete,
            user.MeasurementPreference,
            user.Revision);
    }
}