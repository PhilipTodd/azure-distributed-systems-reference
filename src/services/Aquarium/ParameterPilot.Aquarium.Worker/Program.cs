using Microsoft.Extensions.Configuration;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ParameterPilot.Aquarium.Application.Features.Outbox;
using ParameterPilot.Aquarium.Infrastructure.Persistence;
using ParameterPilot.Aquarium.Worker;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddAquariumOutboxStore(context.Configuration.GetConnectionString("Aquarium"));
        services.AddScoped<AquariumOutboxRelay>();
        services.AddSingleton<IAquariumOutboxPublisher, ServiceBusOutboxPublisher>();
        services.AddSingleton(_ =>
        {
            var serviceBusNamespace = context.Configuration["AquariumOutbox:ServiceBusNamespace"];
            if (string.IsNullOrWhiteSpace(serviceBusNamespace))
            {
                throw new InvalidOperationException("The Aquarium outbox Service Bus namespace is not configured.");
            }

            return new ServiceBusClient(serviceBusNamespace, new ManagedIdentityCredential(), new ServiceBusClientOptions
            {
                RetryOptions = new ServiceBusRetryOptions { MaxRetries = 0, TryTimeout = TimeSpan.FromSeconds(15) }
            });
        });
        services.AddSingleton(serviceProvider => serviceProvider.GetRequiredService<ServiceBusClient>()
            .CreateSender("aquarium-events"));
    })
    .Build();

await host.RunAsync();