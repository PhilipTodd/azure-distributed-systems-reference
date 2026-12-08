using ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ParameterPilot.Aquarium.Application.Abstractions;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Api.Middleware;

internal sealed class AquariumSemanticException(string code) : Exception
{
    public string Code { get; } = code;
}

internal sealed class AquariumErrors : IExceptionHandler
{
    public static void AddAquariumErrors(IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<AquariumErrors>();
    }

    public static Task WriteStatusAsync(StatusCodeContext context) =>
        WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code) = exception switch
        {
            BadHttpRequestException badRequest => (badRequest.StatusCode, null),
            CurrentUserNotFoundException => (403, "aquarium-user-unavailable"),
            ResourceUnavailableException unavailable => (404, unavailable.Code),
            IdempotencyConflictException => (409, "idempotency-key-payload-conflict"),
            TankSelectionPreconditionException => (412, "tank-revision-stale"),
            StaleParameterDefinitionException => (409, "parameter-definition-revision-stale"),
            DbUpdateConcurrencyException => (409, "profile-update-conflict"),
            ParameterDefinitionDataUnavailableException or DbException or DbUpdateException { InnerException: DbException } =>
                (503, context.Request.Path.StartsWithSegments("/internal/v1")
                    ? "measurement-validation-unavailable" : "aquarium-storage-unavailable"),
            DomainException domain => (422, domain.Code),
            AquariumSemanticException semantic => (422, semantic.Code),
            _ => (500, null)
        };

        if (status == 500)
        {
            context.RequestServices.GetRequiredService<ILogger<AquariumErrors>>()
                .LogError("Unexpected Aquarium request failure. Trace identifier: {TraceId}", context.TraceIdentifier);
        }

        await WriteAsync(context, status, code);
        return true;
    }

    private static Task WriteAsync(HttpContext context, int status, string? code = null) =>
        Results.Problem(statusCode: status, extensions: new Dictionary<string, object?>
        {
            ["code"] = code ?? status switch
            {
                400 => "invalid-request",
                401 => "authentication-required",
                403 => "forbidden",
                404 => "not-found",
                405 => "method-not-allowed",
                413 => "request-too-large",
                415 => "unsupported-media-type",
                _ => "request-failed"
            }
        }).ExecuteAsync(context);
}