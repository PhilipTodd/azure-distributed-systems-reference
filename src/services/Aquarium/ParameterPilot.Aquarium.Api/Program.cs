using ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;
using ParameterPilot.Aquarium.Api.Auth;
using ParameterPilot.Aquarium.Api.Endpoints;
using ParameterPilot.Aquarium.Api.Middleware;
using ParameterPilot.Aquarium.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddAquariumSwagger(builder.Configuration);
}

builder.Services.AddAquariumAuthentication(builder.Configuration);
builder.Services.AddAquariumPersistence(builder.Configuration.GetConnectionString("Aquarium"));
builder.Services.AddAquariumUseCases();
builder.Services.AddScoped<ParameterDefinitionsHandler>();
AquariumErrors.AddAquariumErrors(builder.Services);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(AquariumErrors.WriteStatusAsync);
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/v1") || context.Request.Path.StartsWithSegments("/internal/v1"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
    }

    await next(context);
});
app.UseAuthentication();
app.UseAuthorization();

app.MapAquariumEndpoints();
app.MapParameterDefinitionEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseLocalSwagger();
    app.MapGet("/health/live", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();
}

app.Run();

public partial class Program;
