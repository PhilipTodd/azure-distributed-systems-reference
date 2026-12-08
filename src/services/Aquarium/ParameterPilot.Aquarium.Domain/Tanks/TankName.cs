using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

/// <summary>
/// Enforces TANK-01: required, trimmed, 1–100 characters; duplicate names across tanks are allowed.
/// </summary>
public sealed record TankName
{
    public const int MinLength = 1;
    public const int MaxLength = 100;

    public string Value { get; }

    public TankName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("tank-name-required", "Tank name is required.");
        }

        var trimmed = value.Trim();

        if (trimmed.EnumerateRunes().Count() is < MinLength or > MaxLength)
        {
            throw new DomainException(
                "tank-name-length-invalid",
                $"Tank name must be between {MinLength} and {MaxLength} characters.");
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}