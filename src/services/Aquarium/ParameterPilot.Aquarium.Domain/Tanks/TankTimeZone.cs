using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

/// <summary>
/// Enforces TANK-01: required valid IANA timezone identifier with no implicit default.
/// </summary>
public sealed record TankTimeZone
{
    public string IanaId { get; }

    public TankTimeZone(string ianaId)
    {
        if (string.IsNullOrWhiteSpace(ianaId))
        {
            throw new DomainException("tank-timezone-required", "A valid IANA timezone is required.");
        }

        var trimmed = ianaId.Trim();

        if (!TimeZoneInfo.TryConvertIanaIdToWindowsId(trimmed, out _) &&
            !IsValidSystemIanaId(trimmed))
        {
            throw new DomainException(
                "tank-timezone-invalid",
                $"'{trimmed}' is not a recognised IANA timezone identifier.");
        }

        IanaId = trimmed;
    }

    private static bool IsValidSystemIanaId(string id)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(id);
            return tz.HasIanaId;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    public override string ToString() => IanaId;
}