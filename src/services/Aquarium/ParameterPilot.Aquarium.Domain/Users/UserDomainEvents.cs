using System;
using System.Collections.Generic;
using System.Text;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Users;

public sealed record UserRegistered(
    UserId UserId,
    string TenantId,
    string ObjectId,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record UserProfileCompleted(
    UserId UserId,
    MeasurementSystem MeasurementPreference,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;

public sealed record MeasurementPreferenceUpdated(
    UserId UserId,
    MeasurementSystem PreviousPreference,
    MeasurementSystem NewPreference,
    DateTimeOffset OccurredAtUtc) : IDomainEvent;

