using ParameterPilot.Aquarium.Domain.Users;
using ParameterPilot.Aquarium.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace ParameterPilot.Aquarium.Domain.Users;

public sealed class User
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public UserId Id { get; private set; }
    public ExternalIdentity ExternalIdentity { get; private set; } = null!;
    public MeasurementSystem? MeasurementPreference { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public int Revision { get; private set; }

    public bool IsProfileComplete => MeasurementPreference.HasValue;

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Parameterless constructor for persistence hydration
    private User() { }

    public static User Register(UserId id, ExternalIdentity externalIdentity, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(externalIdentity);

        var utcNow = nowUtc.ToUniversalTime();

        var user = new User
        {
            Id = id,
            ExternalIdentity = externalIdentity,
            MeasurementPreference = null,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow,
            Revision = 1
        };

        user._domainEvents.Add(new UserRegistered(
            user.Id,
            externalIdentity.TenantId,
            externalIdentity.ObjectId,
            utcNow));

        return user;
    }

    public void SetMeasurementPreference(MeasurementSystem preference, DateTimeOffset nowUtc)
    {
        if (!Enum.IsDefined(preference))
        {
            throw new DomainException(
                "measurement-preference-invalid",
                "A valid explicit measurement preference (Metric, UsCustomary, or UkImperial) is required.");
        }

        var utcNow = nowUtc.ToUniversalTime();

        if (!MeasurementPreference.HasValue)
        {
            MeasurementPreference = preference;
            UpdatedAtUtc = utcNow;
            Revision++;

            _domainEvents.Add(new UserProfileCompleted(Id, preference, utcNow));
            return;
        }

        if (MeasurementPreference.Value == preference)
        {
            return;
        }

        var previous = MeasurementPreference.Value;
        MeasurementPreference = preference;
        UpdatedAtUtc = utcNow;
        Revision++;

        _domainEvents.Add(new MeasurementPreferenceUpdated(Id, previous, preference, utcNow));
    }

    /// <summary>
    /// Enforces the PROFILE-01 gate before tank creation.
    /// </summary>
    public void EnsureCanCreateTank()
    {
        if (!IsProfileComplete)
        {
            throw new DomainException(
                "profile-incomplete",
                "Registration profile must be completed with an explicit measurement preference before creating a tank.");
        }
    }

    /// <summary>
    /// Enforces the PROFILE-01 gate during API-025 measurement panel validation.
    /// </summary>
    public void EnsureCanRecordMeasurements()
    {
        if (!IsProfileComplete)
        {
            throw new DomainException(
                "profile-incomplete",
                "Registration profile must be completed with an explicit measurement preference before recording measurements.");
        }
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}