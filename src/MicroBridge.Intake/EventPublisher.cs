using Azure.Messaging.ServiceBus;
using MicroBridge.Contracts;
using System.Diagnostics;
using System.Text.Json;

namespace MicroBridge.Intake;

public sealed class EventPublisher(ServiceBusSender sender) : IEventPublisher
{
    public async Task PublishAsync<T>(IntegrationEvent<T> integrationEvent, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Serialize(integrationEvent, IntegrationEventFactory.JsonOptions);

        var message = new ServiceBusMessage(body)
        {
            MessageId = integrationEvent.MessageId.ToString(),
            ContentType = "application/json",
            Subject = integrationEvent.EventType
        };

        // Subscription filters read these properties, not the JSON body.
        message.ApplicationProperties[MessagePropertyKeys.EventType] = integrationEvent.EventType;
        message.ApplicationProperties[MessagePropertyKeys.MessageId] = integrationEvent.MessageId.ToString();

        var operationId = Activity.Current?.TraceId.ToString();
        if (operationId is not null)
            message.ApplicationProperties[MessagePropertyKeys.OperationId] = operationId;

        await sender.SendMessageAsync(message, cancellationToken);
    }
}