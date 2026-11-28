using MicroBridge.Contracts;
using MicroBridge.Intake.Validation;
using static MicroBridge.Intake.IntakeResult;

namespace MicroBridge.Intake;

public sealed class IntakeService(IEventPublisher publisher)
{
    private readonly IEventPublisher _publisher = publisher;


    // Validates CustomerUpdated Payload and publishes to SB Topic
    public async Task<IntakeResult> HandleCustomerUpdatedAsync(CustomerUpdatedPayload payload, CancellationToken ct)
    {
        var result = CustomerUpdatedPayloadValidator.Validate(payload);
        if (!result.IsValid)
        {
            return new ValidationFailed(result.Errors);
        }

        // publish to SB topic
        var integrationEvent = IntegrationEventFactory.Create<CustomerUpdatedPayload>(EventTypes.CustomerUpdated, EventSources.D365, payload);
        await _publisher.PublishAsync<CustomerUpdatedPayload>(integrationEvent, ct);
        return new Accepted(integrationEvent.MessageId);
    }


    // Validates IncidentCreated Payload and publishes to SB Topic
    public async Task<IntakeResult> HandleIncidentCreatedAsync(IncidentCreatedPayload payload, CancellationToken ct) 
    {
        var result = IncidentCreatedPayloadValidator.Validate(payload);
        if (!result.IsValid)
        {
            return new ValidationFailed(result.Errors);
        }

        // publish to SB topic
        var integrationEvent = IntegrationEventFactory.Create<IncidentCreatedPayload>(EventTypes.IncidentCreated, EventSources.ServiceNow, payload);
        await _publisher.PublishAsync<IncidentCreatedPayload>(integrationEvent, ct);
        return new Accepted(integrationEvent.MessageId);
    }
}
