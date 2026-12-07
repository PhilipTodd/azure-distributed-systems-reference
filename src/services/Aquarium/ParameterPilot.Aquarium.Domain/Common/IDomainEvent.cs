using System;
using System.Collections.Generic;
using System.Text;

namespace ParameterPilot.Aquarium.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAtUtc { get; }
}

