using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParameterPilot.Aquarium.Api.Endpoints;

internal sealed record ProfileUpdateRequest
{
    public required string MeasurementSystem { get; init; }
}

internal sealed record TankCreateRequest
{
    public required string Name { get; init; }
    public required string WaterType { get; init; }
    public required string Timezone { get; init; }
    public JsonElement OperatingWaterVolume { get; init; }
}

internal sealed record TankVolumeRequest
{
    public required JsonElement Value { get; init; }
    public required string UnitCode { get; init; }
}

internal sealed record ProfileResponse(
    bool Completed,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? MeasurementSystem);

internal sealed record TankResponse(
    Guid Id, string Name, string WaterType, string Timezone, DateTime CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TankVolumeResponse? OperatingWaterVolume);

internal sealed record TankVolumeResponse(decimal Value, string UnitCode);