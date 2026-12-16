using System.Net;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ParameterPilot.Aquarium.Api.Endpoints;

// Describe manually parsed inputs without changing request binding or validation.
internal sealed record SwaggerInput(Type Body, string? Header = null);

internal static class AquariumSwagger
{
    public static void AddAquariumSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Aquarium API", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
            options.OperationFilter<SwaggerInputFilter>();
        });
    }

    public static void UseLocalSwagger(this WebApplication app)
    {
        app.UseWhen(context => context.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip),
            local =>
            {
                local.UseSwagger();
                local.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("./v1/swagger.json", "Aquarium API v1");
                    options.ConfigObject.ValidatorUrl = null;
                });
            });
    }

    private sealed class SwaggerInputFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<SwaggerInput>().SingleOrDefault() is not { } input)
            {
                return;
            }

            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(input.Body, context.SchemaRepository)
                    }
                }
            };
            if (input.Header is not null)
            {
                operation.Parameters ??= [];
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = input.Header,
                    In = ParameterLocation.Header,
                    Required = true,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                });
            }
        }
    }
}
