using System;
using System.Collections.Generic;
using System.Text;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Users;

public readonly record struct UserId
{
    public Guid Value { get; }

    public UserId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException("user-id-empty", "User ID cannot be empty.");
        }

        Value = value;
    }

    public static UserId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
