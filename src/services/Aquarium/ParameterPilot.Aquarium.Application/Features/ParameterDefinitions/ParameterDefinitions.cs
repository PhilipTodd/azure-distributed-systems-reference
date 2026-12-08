using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Common;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;

public sealed record ParameterUnitRule(
    string UnitCode, string DisplayLabel, int DecimalPlaces, decimal? Minimum, decimal? Maximum);

public sealed record ParameterDefinition(
    Guid ParameterDefinitionId, int DefinitionRevision, string Family, string DisplayName,
    string Quantity, string ReportingBasis, IReadOnlyList<ParameterUnitRule> AllowedUnits,
    IReadOnlyList<string> Qualifiers);

public sealed record DefinitionPair(Guid ParameterDefinitionId, int DefinitionRevision);
public sealed record TankDefinitionList(int TankRevision, IReadOnlyList<ParameterDefinition> Definitions);
public sealed record TankDefinitionSnapshot(bool ProfileCompleted, TankDefinitionList Selection);

public interface IParameterDefinitionStore
{
    Task<TankDefinitionSnapshot?> ReadSelectionAsync(TankId tankId, UserId owner, CancellationToken cancellationToken);
    Task<IReadOnlyList<ParameterDefinition>> ReadCurrentAsync(Guid[] ids, CancellationToken cancellationToken);
    Task<Tank?> LoadOwnedTankAsync(TankId tankId, UserId owner, CancellationToken cancellationToken);
    Task<bool> SaveSelectionAsync(Tank tank, CancellationToken cancellationToken);
}

public sealed class TankSelectionPreconditionException : Exception;
public sealed class StaleParameterDefinitionException : Exception;
public sealed class ParameterDefinitionDataUnavailableException : Exception;

public sealed class ParameterDefinitionsHandler(
    IParameterDefinitionStore definitions, IUserProfileStore profiles, TimeProvider clock)
{
    public async Task<TankDefinitionList> DiscoverAsync(
        TankId tankId, UserId owner, CancellationToken cancellationToken)
    {
        var snapshot = await RequireSelectionAsync(tankId, owner, cancellationToken);
        return snapshot.Selection;
    }

    public async Task<TankDefinitionList> ReplaceAsync(
        TankId tankId, UserId owner, int expectedRevision, Guid[] selection, CancellationToken cancellationToken)
    {
        var tank = await definitions.LoadOwnedTankAsync(tankId, owner, cancellationToken) ?? throw Unavailable();
        if (tank.Revision != expectedRevision)
        {
            throw new TankSelectionPreconditionException();
        }

        var user = await profiles.LoadAsync(owner, cancellationToken)
            ?? throw new CurrentUserNotFoundException("The authenticated Aquarium user is unavailable.");
        user.EnsureCanRecordMeasurements();

        var current = await definitions.ReadCurrentAsync(selection, cancellationToken);
        if (current.Count != selection.Length)
        {
            throw Ineligible();
        }

        tank.ReplaceParameterSelections(owner, selection, clock.GetUtcNow());
        if (!await definitions.SaveSelectionAsync(tank, cancellationToken))
        {
            throw new TankSelectionPreconditionException();
        }

        return new TankDefinitionList(tank.Revision, current);
    }

    public async Task<IReadOnlyList<ParameterDefinition>> ValidateAsync(
        TankId tankId, UserId owner, DefinitionPair[] requested, CancellationToken cancellationToken)
    {
        var snapshot = await RequireSelectionAsync(tankId, owner, cancellationToken);
        if (!snapshot.ProfileCompleted)
        {
            throw new DomainException("profile-incomplete", "The Aquarium profile is incomplete.");
        }

        var eligible = snapshot.Selection.Definitions.ToDictionary(definition => definition.ParameterDefinitionId);
        if (requested.Any(pair => !eligible.ContainsKey(pair.ParameterDefinitionId)))
        {
            throw Ineligible();
        }

        if (requested.Any(pair => eligible[pair.ParameterDefinitionId].DefinitionRevision != pair.DefinitionRevision))
        {
            throw new StaleParameterDefinitionException();
        }

        return requested.Select(pair => eligible[pair.ParameterDefinitionId]).ToArray();
    }

    private async Task<TankDefinitionSnapshot> RequireSelectionAsync(
        TankId tankId, UserId owner, CancellationToken cancellationToken) =>
        await definitions.ReadSelectionAsync(tankId, owner, cancellationToken) ?? throw Unavailable();

    private static ResourceUnavailableException Unavailable() =>
        new("tank-not-found", "The requested tank was not found.");

    private static DomainException Ineligible() =>
        new("parameter-definition-ineligible", "One or more definitions are unavailable for this operation.");
}