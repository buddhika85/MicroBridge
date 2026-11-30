using Azure.Core;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using MicroBridge.Intake;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        // Send worker logs, requests and dependencies to Application Insights.
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Local: set UseAzureCliCredential=true in local.settings.json to use your az login directly.
        // Azure: the setting is absent, so DefaultAzureCredential picks up the managed identity.
        services.AddSingleton(_ =>
        {
            TokenCredential credential =
                string.Equals(Environment.GetEnvironmentVariable("UseAzureCliCredential"), "true", StringComparison.OrdinalIgnoreCase)
                    ? new AzureCliCredential()                  // CLI - use in local debugging
                    : new DefaultAzureCredential();             // use managed identity in production azure

            return new ServiceBusClient(
                Environment.GetEnvironmentVariable("ServiceBusConnection__fullyQualifiedNamespace"),
                credential,
                // Port 5671 (default AMQP) is blocked on this network, so use WebSockets over 443.
                new ServiceBusClientOptions { TransportType = ServiceBusTransportType.AmqpWebSockets });
        });

        services.AddSingleton(sp => sp.GetRequiredService<ServiceBusClient>()
            .CreateSender("integration-events"));

        services.AddSingleton<IEventPublisher, EventPublisher>();
        services.AddSingleton<IntakeService>();
    })
    .Build();

await host.RunAsync();