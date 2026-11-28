using System.Text.Json;
using Azure.Messaging.ServiceBus;
using MicroBridge.Contracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace MicroBridge.CustomerConsumer;

public sealed class CustomerUpdatedConsumerFunction(
    CustomerConsumerService service,                                                                // service class which talks with COSMOS DB
    ILogger<CustomerUpdatedConsumerFunction> logger)
{
    [Function(nameof(CustomerUpdatedConsumerFunction))]
    public async Task Run(
        [ServiceBusTrigger("integration-events", "customers-to-cosmos",                             // SB Topic & SB Topic SQL Filter - which filters EventType = "customer-updated"
            Connection = "ServiceBusConnection", AutoCompleteMessages = false)]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions actions,
        CancellationToken cancellationToken)
    {
        IntegrationEvent<CustomerUpdatedPayload>? integrationEvent;
        try
        {
            integrationEvent = JsonSerializer.Deserialize<IntegrationEvent<CustomerUpdatedPayload>>(
                message.Body.ToString(), IntegrationEventFactory.JsonOptions);
        }
        catch (JsonException ex)
        {
            // DEAD-LETTER on INVALID JSON
            // A bad message can never succeed, so dead-letter it now instead of retrying.
            await actions.DeadLetterMessageAsync(message,
                deadLetterReason: "InvalidJson",
                deadLetterErrorDescription: ex.Message,
                cancellationToken: cancellationToken);
            return;
        }

        // DEAD-LETTER on BLANK PAYLOAD or NO CUSTOMER ID
        if (integrationEvent?.Payload is null || string.IsNullOrWhiteSpace(integrationEvent.Payload.CustomerId))
        {
            await actions.DeadLetterMessageAsync(message,
                deadLetterReason: "InvalidPayload",
                deadLetterErrorDescription: "Body is empty or CustomerId is missing.",
                cancellationToken: cancellationToken);
            return;
        }

        // If this throws (e.g. Cosmos down), abandon the message so Service Bus redelivers it
        // straight away (instead of waiting for the lock to expire). After MaxDeliveryCount (5)
        // it moves to the dead-letter queue. The exception is rethrown, not hidden.
        ConsumeResult result;
        try
        {
            //  COSMOS 
            // INSERTS if document for customer Id not exists
            // UPSERTS if document for customer Id exists but stale
            // IF SAME OR OLDER MESSAGE SKIPS UPSERT
            result = await service.HandleAsync(integrationEvent, cancellationToken);                    
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process message {MessageId}; abandoning", message.MessageId);

            // ON Exception
            // Abandons message
            // SB can retry delivering to max count
            // After max count SB will move message to DEAD LETTER QUEUE
            await actions.AbandonMessageAsync(message, cancellationToken: cancellationToken);
            throw;
        }

        logger.LogInformation(
            "customer-updated {MessageId} for customer {CustomerId}: {Result}",
            integrationEvent.MessageId, integrationEvent.Payload.CustomerId, result);

        await actions.CompleteMessageAsync(message, cancellationToken);
    }
}
