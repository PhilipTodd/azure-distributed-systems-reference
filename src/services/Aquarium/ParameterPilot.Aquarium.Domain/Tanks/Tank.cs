using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Tanks;

public sealed class Tank
{
    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<TankAccess> _accessGrants = [];
    private readonly List<TankParameterSelection> _parameterSelections = [];

    public const int MaxParameterSelections = 50;

    public TankId Id { get; private set; }
    public UserId OwnerUserId { get; private set; }
    public TankName Name { get; private set; } = null!;
    public WaterType WaterType { get; private set; }
    public TankTimeZone TimeZone { get; private set; } = null!;
    public WaterVolume? EstimatedVolume { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public int Revision { get; private set; }

    public IReadOnlyCollection<TankAccess> AccessGrants => _accessGrants.AsReadOnly();
    public IReadOnlyCollection<TankParameterSelection> ParameterSelections => _parameterSelections.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Tank() { }

    public static Tank Create(
        TankId id,
        User owner,
        TankName name,
        WaterType waterType,
        TankTimeZone timeZone,
        WaterVolume? estimatedVolume,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(timeZone);

        // Enforce PROFILE-01 registration gate before tank creation
        owner.EnsureCanCreateTank();

        if (!Enum.IsDefined(waterType))
        {
            throw new DomainException(
                "tank-water-type-invalid",
                "Water type must be Freshwater or Marine.");
        }

        var utcNow = nowUtc.ToUniversalTime();

        var tank = new Tank
        {
            Id = id,
            OwnerUserId = owner.Id,
            Name = name,
            WaterType = waterType,
            TimeZone = timeZone,
            EstimatedVolume = estimatedVolume,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow,
            Revision = 1
        };

        tank._accessGrants.Add(new TankAccess(id, owner.Id, utcNow));

        tank._domainEvents.Add(new TankCreated(
            tank.Id,
            tank.OwnerUserId,
            tank.Name.Value,
            tank.WaterType,
            tank.TimeZone.IanaId,
            tank.EstimatedVolume?.Amount,
            tank.EstimatedVolume?.Unit,
            utcNow));

        return tank;
    }

    public void UpdateProfile(
        UserId actorUserId,
        TankName name,
        TankTimeZone timeZone,
        WaterVolume? estimatedVolume,
        DateTimeOffset nowUtc)
    {
        EnsureOwnedBy(actorUserId);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(timeZone);

        var utcNow = nowUtc.ToUniversalTime();

        Name = name;
        TimeZone = timeZone;
        EstimatedVolume = estimatedVolume;
        UpdatedAtUtc = utcNow;
        Revision++;

        _domainEvents.Add(new TankProfileUpdated(Id, actorUserId, Revision, utcNow));
    }

    public void ReplaceParameterSelections(
        UserId actorUserId,
        IEnumerable<Guid> parameterDefinitionIds,
        DateTimeOffset nowUtc)
    {
        EnsureOwnedBy(actorUserId);
        ArgumentNullException.ThrowIfNull(parameterDefinitionIds);

        var distinctIds = parameterDefinitionIds.ToList();

        if (distinctIds.Count > MaxParameterSelections || distinctIds.Contains(Guid.Empty))
        {
            throw new DomainException(
                "tank-parameter-selection-invalid",
                "Select at most 50 nonempty parameter definition IDs.");
        }
        if (distinctIds.Distinct().Count() != distinctIds.Count)
        {
            throw new DomainException(
                "tank-parameter-selection-duplicate",
                "Duplicate parameter definition IDs are not permitted.");
        }

        var utcNow = nowUtc.ToUniversalTime();

        var existingIds = _parameterSelections.Select(selection => selection.ParameterDefinitionId).ToHashSet();
        var requestedIds = distinctIds.ToHashSet();
        _parameterSelections.RemoveAll(selection => !requestedIds.Contains(selection.ParameterDefinitionId));
        foreach (var definitionId in distinctIds.Where(id => !existingIds.Contains(id)))
        {
            _parameterSelections.Add(new TankParameterSelection(Id, definitionId, utcNow));
        }

        UpdatedAtUtc = utcNow;
        Revision++;

        _domainEvents.Add(new TankParameterDefinitionsUpdated(
            Id,
            actorUserId,
            distinctIds.AsReadOnly(),
            Revision,
            utcNow));
    }

    /// <summary>
    /// Enforces ADR-021 single-owner isolation.
    /// </summary>
    public void EnsureOwnedBy(UserId actorUserId)
    {
        if (OwnerUserId != actorUserId)
        {
            throw new DomainException(
                "tank-access-denied",
                "The authenticated user does not own this tank.");
        }
    }

    /// <summary>
    /// Enforces MEAS-05 eligibility during API-025 measurement panel batch validation.
    /// </summary>
    public void EnsureHasSelectedDefinitions()
    {
        if (_parameterSelections.Count == 0)
        {
            throw new DomainException(
                "tank-no-selected-definitions",
                "At least one parameter definition must be selected before recording measurements.");
        }
    }

    public bool IsDefinitionSelected(Guid parameterDefinitionId) =>
        _parameterSelections.Any(s => s.ParameterDefinitionId == parameterDefinitionId);

    public void ClearDomainEvents() => _domainEvents.Clear();
}