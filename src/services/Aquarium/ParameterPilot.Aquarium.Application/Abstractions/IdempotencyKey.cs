using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Application.Abstractions;

/// <summary>
/// Bounded idempotency key passed from API edge into the transactional storage boundary (API conventions / ADR-007).
/// </summary>
public readonly record struct IdempotencyKey
{
    public const int MinLength = 16;
    public const int MaxLength = 128;

    public string Value { get; }

    public IdempotencyKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("idempotency-key-required", "Idempotency-Key is required.");
        }

        var trimmed = value.Trim();

        if (trimmed.Length is < MinLength or > MaxLength)
        {
            throw new DomainException(
                "idempotency-key-invalid",
                $"Idempotency-Key must be between {MinLength} and {MaxLength} characters.");
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}