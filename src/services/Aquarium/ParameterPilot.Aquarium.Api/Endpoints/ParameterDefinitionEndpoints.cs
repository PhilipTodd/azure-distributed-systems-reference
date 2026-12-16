using System.Text.Json;
using System.Globalization;
using System.Text.Json.Serialization;
using ParameterPilot.Aquarium.Api.Auth;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;
using ParameterPilot.Aquarium.Domain.Tanks;

namespace ParameterPilot.Aquarium.Api.Endpoints;

internal static class ParameterDefinitionEndpoints
{
    public static void MapParameterDefinitionEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/tanks/{tankId}/parameter-definitions", DiscoverAsync)
            .RequireAuthorization(AquariumAuthentication.UiRead);
        routes.MapPut("/api/v1/tanks/{tankId}/parameter-definitions/selection", ReplaceAsync)
            .WithMetadata(new SwaggerInput(typeof(SelectionRequest), "If-Match"))
            .RequireAuthorization(AquariumAuthentication.UiWrite);
        routes.MapPost("/internal/v1/tanks/{tankId}/measurement-validation-context", ValidateAsync)
            .WithMetadata(new SwaggerInput(typeof(ValidationRequest)))
            .RequireAuthorization(AquariumAuthentication.TrackingRead);
    }

    private const int MaxValidationResponseBytes = 256 * 1024;

    private static async Task<IResult> DiscoverAsync(
        string tankId, ICurrentUserAccessor users, ParameterDefinitionsHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var id = ReadTankId(tankId);
        var result = await handler.DiscoverAsync(id, actor, cancellationToken);
        return Results.Ok(new { tankId = id.Value, definitions = result.Definitions.Select(ToResponse) });
    }

    private static async Task<IResult> ReplaceAsync(
        string tankId, HttpContext context, ICurrentUserAccessor users, ParameterDefinitionsHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var id = ReadTankId(tankId);
        var value = context.Request.Headers.IfMatch;
        if (value.Count != 1 || value[0] is not { Length: >= 3 } tag || tag[0] != '"' || tag[^1] != '"' ||
            !int.TryParse(tag.AsSpan(1, tag.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var revision) ||
            revision < 1 || tag != FormatETag(revision))
        {
            throw new BadHttpRequestException("A single strong tank ETag is required.");
        }

        var request = await AquariumRequestBody.ReadAsync<SelectionRequest>(context.Request, cancellationToken);
        var ids = request.ParameterDefinitionIds.Select(ReadId).ToArray();
        CheckDefinitionIds(ids, minimum: 0);
        var result = await handler.ReplaceAsync(id, actor, revision, ids, cancellationToken);
        return ListResponse(context.Response, id, result);
    }

    private static async Task<IResult> ValidateAsync(
        string tankId, HttpRequest request, ICurrentUserAccessor users, ParameterDefinitionsHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var id = ReadTankId(tankId);
        var input = await AquariumRequestBody.ReadAsync<ValidationRequest>(request, cancellationToken);
        if (input.Definitions.Any(pair => pair is null || pair.DefinitionRevision < 1))
        {
            throw new BadHttpRequestException("Each definition requires a positive revision.");
        }

        var pairs = input.Definitions.Select(pair => new DefinitionPair(
            ReadId(pair!.ParameterDefinitionId), pair.DefinitionRevision)).ToArray();
        CheckDefinitionIds(pairs.Select(pair => pair.ParameterDefinitionId).ToArray(), minimum: 1);
        var result = await handler.ValidateAsync(id, actor, pairs, cancellationToken);
        var body = JsonSerializer.SerializeToUtf8Bytes(
            new { tankId = id.Value, profileCompleted = true, definitions = result.Select(ToResponse) },
            JsonSerializerOptions.Web);
        if (body.Length > MaxValidationResponseBytes)
        {
            throw new ParameterDefinitionDataUnavailableException();
        }

        return Results.Bytes(body, "application/json; charset=utf-8");
    }

    private static IResult ListResponse(HttpResponse response, TankId tankId, TankDefinitionList list)
    {
        response.Headers.ETag = FormatETag(list.TankRevision);
        return Results.Ok(new { tankId = tankId.Value, definitions = list.Definitions.Select(ToResponse) });
    }

    private static DefinitionResponse ToResponse(ParameterDefinition definition) => new(
        definition.ParameterDefinitionId, definition.DefinitionRevision, definition.Family, definition.DisplayName,
        definition.Quantity, definition.ReportingBasis, definition.AllowedUnits.Select(unit =>
            new UnitResponse(unit.UnitCode, unit.DisplayLabel, unit.DecimalPlaces, unit.Minimum, unit.Maximum)),
        definition.Qualifiers);

    private static Guid ReadId(string? value) =>
        Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty
            ? id
            : throw new BadHttpRequestException("Invalid identifier.");

    private static TankId ReadTankId(string tankId) => new(ReadId(tankId));

    private static string FormatETag(int revision) => $"\"{revision.ToString(CultureInfo.InvariantCulture)}\"";

    private static void CheckDefinitionIds(Guid[] ids, int minimum)
    {
        if (ids.Length < minimum || ids.Length > Tank.MaxParameterSelections || ids.Distinct().Count() != ids.Length)
        {
            throw new BadHttpRequestException("Invalid definition count or duplicate definition IDs.");
        }
    }

    private sealed record SelectionRequest
    {
        public required string?[] ParameterDefinitionIds { get; init; }
    }

    private sealed record ValidationRequest
    {
        public required PairRequest?[] Definitions { get; init; }
    }

    private sealed record PairRequest
    {
        public required string ParameterDefinitionId { get; init; }
        [JsonNumberHandling(JsonNumberHandling.Strict)]
        public required int DefinitionRevision { get; init; }
    }

    private sealed record DefinitionResponse(
        Guid ParameterDefinitionId, int DefinitionRevision, string Family, string DisplayName,
        string Quantity, string ReportingBasis, IEnumerable<UnitResponse> AllowedUnits,
        IReadOnlyList<string> Qualifiers);

    private sealed record UnitResponse(string UnitCode, string DisplayLabel, int DecimalPlaces,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Minimum,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Maximum);
}
