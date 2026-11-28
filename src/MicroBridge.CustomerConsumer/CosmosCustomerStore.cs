using System.Net;
using Microsoft.Azure.Cosmos;

namespace MicroBridge.CustomerConsumer;

/// <summary>
/// Cosmos DB store. Container partition key path must be /customerId.
/// For each customer latest updated record will be stored.
/// </summary>
public sealed class CosmosCustomerStore(Container container) : ICustomerStore
{
    public async Task<CustomerDocument?> GetAsync(string customerId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await container.ReadItemAsync<CustomerDocument>(
                id: customerId,
                partitionKey: new PartitionKey(customerId),
                cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null; // first time we see this customer
        }
    }

    public async Task UpsertAsync(CustomerDocument document, CancellationToken cancellationToken)
    {
        await container.UpsertItemAsync(
            document,
            new PartitionKey(document.CustomerId),
            cancellationToken: cancellationToken);
    }
}
