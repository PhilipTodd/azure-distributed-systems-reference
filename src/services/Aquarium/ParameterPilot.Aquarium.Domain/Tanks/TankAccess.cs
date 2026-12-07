using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Domain.Tanks;

public enum TankAccessRole
{
    Owner = 1
}

/// <summary>
/// Explicit single-owner access record (ADR-021 / data.md).
/// </summary>
public sealed class TankAccess
{
    public TankId TankId { get; private set; }
    public UserId UserId { get; private set; }
    public TankAccessRole Role { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }

    private TankAccess() { }

    internal TankAccess(TankId tankId, UserId userId, DateTimeOffset grantedAtUtc)
    {
        TankId = tankId;
        UserId = userId;
        Role = TankAccessRole.Owner;
        GrantedAtUtc = grantedAtUtc.ToUniversalTime();
    }
}