using System;
using System.Collections.Generic;
using System.Text;

namespace ParameterPilot.Aquarium.Domain.Users;

/// <summary>
/// Explicit user measurement preference required prior to tank creation or measurement entry (PROFILE-01).
/// No implicit default is permitted.
/// </summary>
public enum MeasurementSystem
{
    Metric = 1,
    UsCustomary = 2,
    UkImperial = 3
}