using ParameterPilot.Aquarium.Api.Auth;
using ParameterPilot.Aquarium.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAquariumAuthentication(builder.Configuration);
builder.Services.AddAquariumPersistence(builder.Configuration.GetConnectionString("Aquarium"));

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }));
}

app.Run();