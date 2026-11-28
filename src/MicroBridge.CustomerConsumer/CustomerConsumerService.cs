using MicroBridge.Contracts;

namespace MicroBridge.CustomerConsumer;

public sealed class CustomerConsumerService(ICustomerStore store)
{
    public async Task<ConsumeResult> HandleAsync(
        IntegrationEvent<CustomerUpdatedPayload> integrationEvent,
        CancellationToken cancellationToken)
    {
        var payload = integrationEvent.Payload;

        // Do we have customer document already in cosmos for this customer Id ?
        var stored = await store.GetAsync(payload.CustomerId, cancellationToken);

        // Idempotency Guard
        // Older or replayed events never overwrite newer state.
        if (stored is not null && integrationEvent.OccurredAtUtc <= stored.LastOccurredAtUtc)
            return ConsumeResult.SkippedStale;

        var document = new CustomerDocument(
            Id: payload.CustomerId,
            CustomerId: payload.CustomerId,
            FullName: payload.FullName,
            Phone: payload.Phone,
            Email: payload.Email,
            LastMessageId: integrationEvent.MessageId,
            LastOccurredAtUtc: integrationEvent.OccurredAtUtc);

        // upsert - insert or update
        await store.UpsertAsync(document, cancellationToken);
        return ConsumeResult.Upserted;
    }
}
