using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

/// <summary>
/// Unambiguous volume units (PROFILE-01 / TANK-01). Ambiguous generic "gallon" is disallowed.
/// </summary>
public enum VolumeUnit
{
    Litres = 1,
    UsGallons = 2,
    UkImperialGallons = 3
}

/// <summary>
/// Preserves entered quantity and unit without repeated rewrites on profile preference changes (TANK-01).
/// </summary>
public sealed record WaterVolume
{
    private const decimal LitresPerUsGallon = 3.785411784m;
    private const decimal LitresPerUkImperialGallon = 4.54609m;
    public const decimal MinAmount = 0.000001m;
    public const decimal MaxAmount = 1_000_000m;

    public decimal Amount { get; }
    public VolumeUnit Unit { get; }

    public WaterVolume(decimal amount, VolumeUnit unit)
    {
        if (amount is < MinAmount or > MaxAmount || amount % MinAmount != 0)
        {
            throw new DomainException(
                "tank-volume-out-of-range",
                $"Estimated operating water volume must be between {MinAmount} and {MaxAmount} with at most six decimal places.");
        }

        if (!Enum.IsDefined(unit))
        {
            throw new DomainException(
                "tank-volume-unit-invalid",
                "An explicit volume unit (Litres, UsGallons, or UkImperialGallons) is required.");
        }

        Amount = amount;
        Unit = unit;
    }

    public decimal ToLitres() => Unit switch
    {
        VolumeUnit.Litres => Amount,
        VolumeUnit.UsGallons => Amount * LitresPerUsGallon,
        VolumeUnit.UkImperialGallons => Amount * LitresPerUkImperialGallon,
        _ => throw new DomainException("tank-volume-unit-invalid", "Unsupported volume unit.")
    };

    public decimal ConvertTo(VolumeUnit targetUnit)
    {
        if (!Enum.IsDefined(targetUnit))
        {
            throw new DomainException("tank-volume-unit-invalid", "Target volume unit is invalid.");
        }

        if (Unit == targetUnit)
        {
            return Amount;
        }

        var litres = ToLitres();

        return targetUnit switch
        {
            VolumeUnit.Litres => litres,
            VolumeUnit.UsGallons => litres / LitresPerUsGallon,
            VolumeUnit.UkImperialGallons => litres / LitresPerUkImperialGallon,
            _ => throw new DomainException("tank-volume-unit-invalid", "Unsupported target volume unit.")
        };
    }

    public decimal ConvertForPreference(MeasurementSystem preference) => preference switch
    {
        MeasurementSystem.Metric => ConvertTo(VolumeUnit.Litres),
        MeasurementSystem.UsCustomary => ConvertTo(VolumeUnit.UsGallons),
        MeasurementSystem.UkImperial => ConvertTo(VolumeUnit.UkImperialGallons),
        _ => throw new DomainException("measurement-preference-invalid", "Unsupported measurement preference.")
    };
}