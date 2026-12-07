namespace ParameterPilot.Aquarium.Application.Abstractions;

public sealed class CurrentUserNotFoundException(string message) : Exception(message);

public sealed class ResourceUnavailableException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class IdempotencyConflictException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}