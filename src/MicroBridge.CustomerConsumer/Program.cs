using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using MicroBridge.CustomerConsumer;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        // Send worker logs, requests and dependencies to Application Insights.
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Local: set UseAzureCliCredential=true in local.settings.json to use your az login.
        // Azure: the setting is absent, so DefaultAzureCredential picks up the managed identity.
        services.AddSingleton(_ =>
        {
            TokenCredential credential =
                string.Equals(Environment.GetEnvironmentVariable("UseAzureCliCredential"), "true", StringComparison.OrdinalIgnoreCase)
                    ? new AzureCliCredential()
                    : new DefaultAzureCredential();

            return new CosmosClient(
                Environment.GetEnvironmentVariable("CosmosDb__Endpoint"),
                credential,
                new CosmosClientOptions
                {
                    // Gateway mode uses HTTPS on 443 only (direct mode needs extra TCP ports).
                    ConnectionMode = ConnectionMode.Gateway,
                    UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
                });
        });

        services.AddSingleton<ICustomerStore>(sp =>
            new CosmosCustomerStore(sp.GetRequiredService<CosmosClient>().GetContainer("microbridge", "customers")));

        services.AddSingleton<CustomerConsumerService>();
    })
    .Build();

await host.RunAsync();
