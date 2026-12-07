using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Features.Tanks;

public sealed record GetTankQuery(
    UserId OwnerUserId,
    Guid TankId);

public sealed class GetTankHandler(ITankStore tankStore)
{
    public async Task<TankResult> HandleAsync(
        GetTankQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tankId = new TankId(query.TankId);

        var tank = await tankStore.FindOwnedByIdAsync(tankId, query.OwnerUserId, cancellationToken)
            ?? throw new ResourceUnavailableException(
                "tank-not-found",
                "The requested tank was not found.");

        return CreateTankHandler.ToResult(tank);
    }
}