using ParameterPilot.Aquarium.Api.Middleware;
using System.Globalization;
using ParameterPilot.Aquarium.Api.Auth;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Application.Features.Profile;
using ParameterPilot.Aquarium.Application.Features.Tanks;
using ParameterPilot.Aquarium.Domain.Tanks;
using ParameterPilot.Aquarium.Domain.Users;

namespace ParameterPilot.Aquarium.Api.Endpoints;

internal static class AquariumEndpoints
{
    private const string TankById = nameof(TankById);

    public static void AddAquariumUseCases(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<GetProfileHandler>();
        services.AddScoped<UpdateProfileHandler>();
        services.AddScoped<CreateTankHandler>();
        services.AddScoped<GetTankHandler>();
    }

    public static void MapAquariumEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/api/v1");
        api.MapGet("/me/profile", GetProfileAsync).RequireAuthorization(AquariumAuthentication.UiRead);
        api.MapPut("/me/profile", UpdateProfileAsync)
            .WithMetadata(new SwaggerInput(typeof(ProfileUpdateRequest)))
            .RequireAuthorization(AquariumAuthentication.UiWrite);
        api.MapPost("/tanks", CreateTankAsync)
            .WithMetadata(new SwaggerInput(typeof(TankCreateRequest), "Idempotency-Key"))
            .RequireAuthorization(AquariumAuthentication.UiWrite);
        api.MapGet("/tanks/{tankId}", GetTankAsync).WithName(TankById)
            .RequireAuthorization(AquariumAuthentication.UiRead);
    }

    private static async Task<IResult> GetProfileAsync(
        ICurrentUserAccessor users, GetProfileHandler handler, CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var result = await handler.HandleAsync(new(actor), cancellationToken);
        return Results.Ok(new ProfileResponse(result.IsComplete, MeasurementSystemCode(result.MeasurementPreference)));
    }

    private static async Task<IResult> UpdateProfileAsync(
        HttpRequest request, ICurrentUserAccessor users, UpdateProfileHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var input = await AquariumRequestBody.ReadAsync<ProfileUpdateRequest>(request, cancellationToken);
        var preference = input.MeasurementSystem switch
        {
            "metric" => MeasurementSystem.Metric,
            "usCustomary" => MeasurementSystem.UsCustomary,
            "ukImperial" => MeasurementSystem.UkImperial,
            _ => throw new AquariumSemanticException("measurement-preference-invalid")
        };
        var result = await handler.HandleAsync(new(actor, preference), cancellationToken);
        return Results.Ok(new ProfileResponse(result.IsComplete, MeasurementSystemCode(result.MeasurementPreference)));
    }

    private static async Task<IResult> CreateTankAsync(
        HttpContext context, LinkGenerator links, ICurrentUserAccessor users, CreateTankHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        var values = context.Request.Headers["Idempotency-Key"];
        if (values.Count != 1 || string.IsNullOrWhiteSpace(values[0]) ||
            values[0]!.Length is < IdempotencyKey.MinLength or > IdempotencyKey.MaxLength)
        {
            throw new BadHttpRequestException("A single valid Idempotency-Key is required.");
        }

        var input = await AquariumRequestBody.ReadAsync<TankCreateRequest>(context.Request, cancellationToken);
        var waterType = input.WaterType switch
        {
            "freshwater" => WaterType.Freshwater,
            "marine" => WaterType.Marine,
            _ => throw new AquariumSemanticException("tank-water-type-invalid")
        };
        if (input.Timezone.Length > 100)
        {
            throw new AquariumSemanticException("tank-timezone-invalid");
        }

        var result = await handler.HandleAsync(new(actor, new IdempotencyKey(values[0]!),
            input.Name, waterType, input.Timezone, AquariumRequestBody.ReadVolume(input.OperatingWaterVolume)),
            cancellationToken);
        SetETag(context.Response, result.Tank.Revision);
        var location = links.GetPathByName(context, TankById, new { tankId = result.Tank.Id })
            ?? throw new InvalidOperationException("Could not generate the tank resource path.");
        return Results.Created(location, ToResponse(result.Tank));
    }

    private static async Task<IResult> GetTankAsync(
        string tankId, HttpResponse response, ICurrentUserAccessor users, GetTankHandler handler,
        CancellationToken cancellationToken)
    {
        var actor = await users.GetRequiredUserIdAsync(cancellationToken);
        if (!Guid.TryParseExact(tankId, "D", out var id) || id == Guid.Empty)
        {
            throw new BadHttpRequestException("A valid tank ID is required.");
        }

        var result = await handler.HandleAsync(new(actor, id), cancellationToken);
        SetETag(response, result.Revision);
        return Results.Ok(ToResponse(result));
    }

    private static void SetETag(HttpResponse response, int revision) =>
        response.Headers.ETag = $"\"{revision.ToString(CultureInfo.InvariantCulture)}\"";

    private static string? MeasurementSystemCode(MeasurementSystem? system) => system switch
    {
        null => null,
        MeasurementSystem.Metric => "metric",
        MeasurementSystem.UsCustomary => "usCustomary",
        MeasurementSystem.UkImperial => "ukImperial",
        _ => throw new InvalidOperationException("Unknown stored measurement system.")
    };

    private static TankResponse ToResponse(TankResult tank) => new(
        tank.Id,
        tank.Name,
        tank.WaterType switch
        {
            WaterType.Freshwater => "freshwater",
            WaterType.Marine => "marine",
            _ => throw new InvalidOperationException("Unknown stored water type.")
        },
        tank.TimeZone,
        tank.CreatedAtUtc.UtcDateTime,
        tank.EstimatedVolume is { } volume ? new TankVolumeResponse(volume.Amount, volume.Unit switch
        {
            VolumeUnit.Litres => "L",
            VolumeUnit.UsGallons => "gal-US",
            VolumeUnit.UkImperialGallons => "gal-UK",
            _ => throw new InvalidOperationException("Unknown stored volume unit.")
        }) : null);
}
