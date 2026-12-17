using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using ParameterPilot.Aquarium.Api.Auth;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ParameterPilot.Aquarium.Api.Endpoints;

// Describe manually parsed inputs without changing request binding or validation.
internal sealed record SwaggerInput(Type Body, string? Header = null);

internal static class AquariumSwagger
{
    private const string Callback = "/swagger/oauth2-redirect.html";
    private const string Origin = "https://localhost:7092";
    private const string OAuth = "ExternalID";

    public static void AddAquariumSwagger(this IServiceCollection services, IConfiguration configuration)
    {
        var identity = configuration.GetSection(AquariumAuthentication.SectionName);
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
            if (identity.Exists())
            {
                var authority = $"{identity["Instance"]!.TrimEnd('/')}/{identity["TenantId"]}/oauth2/v2.0";
                var resource = $"api://{identity["ClientId"]}";
                options.AddSecurityDefinition(OAuth, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    Flows = new OpenApiOAuthFlows
                    {
                        AuthorizationCode = new OpenApiOAuthFlow
                        {
                            AuthorizationUrl = new Uri($"{authority}/authorize"),
                            TokenUrl = new Uri($"{authority}/token"),
                            Scopes = new Dictionary<string, string>
                            {
                                [$"{resource}/Aquarium.Read"] = "Read your profile and tanks",
                                [$"{resource}/Aquarium.Write"] = "Update your profile and tanks"
                            }
                        }
                    }
                });
            }
            options.OperationFilter<AuthorizationFilter>();
            options.OperationFilter<SwaggerInputFilter>();
        });
    }

    public static void UseLocalSwagger(this WebApplication app)
    {
        var identity = app.Configuration.GetSection(AquariumAuthentication.SectionName);
        app.UseWhen(context => context.Request.Path.StartsWithSegments("/swagger") &&
            context.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip),
            local =>
            {
                local.Use(async (context, next) =>
                {
                    context.Response.OnStarting(() =>
                    {
                        context.Response.Headers.CacheControl = "no-store";
                        context.Response.Headers["Referrer-Policy"] = "no-referrer";
                        return Task.CompletedTask;
                    });
                    if (context.Request.Path.StartsWithSegments(Callback) &&
                        (!identity.Exists() || !IsSignInOrigin(context.Request)))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }
                    await next(context);
                });
                local.UseSwagger(options => options.PreSerializeFilters.Add((document, request) =>
                {
                    if (!IsSignInOrigin(request))
                    {
                        document.Components?.SecuritySchemes?.Remove(OAuth);
                        foreach (var path in document.Paths.Values)
                        {
                            if (path.Operations is null) continue;
                            foreach (var operation in path.Operations.Values)
                            {
                                operation.Security = operation.Security?
                                    .Where(requirement => !requirement.Keys.Any(key => key.Reference.Id == OAuth)).ToList();
                            }
                        }
                    }
                }));
                local.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("./v1/swagger.json", "Aquarium API v1");
                    options.ConfigObject.ValidatorUrl = null;
                    options.ConfigObject.PersistAuthorization = false;
                    if (identity.Exists())
                    {
                        options.OAuthClientId(identity["UiClientId"]);
                        options.OAuthUsePkce();
                        options.OAuth2RedirectUrl(Origin + Callback);
                        // Keep the authorization response out of HTTP request logs.
                        options.OAuthAdditionalQueryStringParams(new() { ["response_mode"] = "fragment" });
                        options.OAuthScopes($"api://{identity["ClientId"]}/Aquarium.Read",
                            $"api://{identity["ClientId"]}/Aquarium.Write");
                    }
                });
            });
    }

    private static bool IsSignInOrigin(HttpRequest request) =>
        request.IsHttps && request.Host == new HostString("localhost", 7092);

    private sealed class AuthorizationFilter(IConfiguration configuration) : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var policy = context.ApiDescription.ActionDescriptor.EndpointMetadata
                .OfType<IAuthorizeData>().SingleOrDefault()?.Policy;
            if (policy is null) return;

            operation.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [] }
            ];
            if (policy == AquariumAuthentication.TrackingRead)
            {
                operation.Description = "Tracking only. Requires a delegated Tracking caller with Aquarium.Read.";
                return;
            }

            var scope = policy switch
            {
                AquariumAuthentication.UiRead => "Aquarium.Read",
                AquariumAuthentication.UiWrite => "Aquarium.Write",
                _ => null
            };
            var resource = configuration["ExternalIdentity:ClientId"];
            if (scope is null || resource is null) return;
            operation.Security.Insert(0, new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(OAuth, context.Document)] = [$"api://{resource}/{scope}"]
            });
        }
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
