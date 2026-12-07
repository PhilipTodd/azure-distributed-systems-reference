using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

public readonly record struct TankId
{
    public Guid Value { get; }

    public TankId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException("tank-id-empty", "Tank ID cannot be empty.");
        }

        Value = value;
    }

    public static TankId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}