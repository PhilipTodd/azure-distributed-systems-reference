using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

/// <summary>
/// Associates a tank with an explicitly selected parameter definition GUID (MEAS-05 / ADR-023).
/// </summary>
public sealed class TankParameterSelection
{
    public TankId TankId { get; private set; }
    public Guid ParameterDefinitionId { get; private set; }
    public DateTimeOffset SelectedAtUtc { get; private set; }

    private TankParameterSelection() { }

    internal TankParameterSelection(TankId tankId, Guid parameterDefinitionId, DateTimeOffset selectedAtUtc)
    {
        if (parameterDefinitionId == Guid.Empty)
        {
            throw new DomainException(
                "parameter-definition-id-empty",
                "Parameter definition ID cannot be empty.");
        }

        TankId = tankId;
        ParameterDefinitionId = parameterDefinitionId;
        SelectedAtUtc = selectedAtUtc.ToUniversalTime();
    }
}