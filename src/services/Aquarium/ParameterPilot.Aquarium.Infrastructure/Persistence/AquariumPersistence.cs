using ParameterPilot.Aquarium.Application.Features.Outbox;
using ParameterPilot.Aquarium.Application.Features.ParameterDefinitions;
using Microsoft.Extensions.DependencyInjection;
using ParameterPilot.Aquarium.Application.Abstractions;

namespace ParameterPilot.Aquarium.Infrastructure.Persistence;

public static class AquariumPersistence
{
    public static IServiceCollection AddAquariumPersistence(
        this IServiceCollection services, string? connectionString)
    {
        AddDatabase(services, connectionString);
        services.AddScoped<IUserIdentityStore, SqlUserIdentityStore>();
        services.AddScoped<IUserProfileStore, SqlUserProfileStore>();
        services.AddScoped<ITankStore, SqlTankStore>();
        services.AddScoped<IParameterDefinitionStore, SqlParameterDefinitionStore>();
        return services;
    }

    public static IServiceCollection AddAquariumOutboxStore(this IServiceCollection services, string? connectionString)
    {
        AddDatabase(services, connectionString);
        services.AddScoped<IAquariumOutboxStore, SqlAquariumOutboxStore>();
        return services;
    }

    private static void AddDatabase(IServiceCollection services, string? connectionString) =>
        services.AddDbContext<AquariumDbContext>(options =>
            AquariumDbContext.ConfigureSqlServer(options, connectionString ??
                throw new InvalidOperationException("The Aquarium SQL connection is not configured.")));
}