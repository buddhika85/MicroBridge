namespace MicroBridge.CustomerConsumer;

public interface ICustomerStore
{
    /// <summary>
    /// Returns the stored customer document for this customer id,
    /// or null if the customer has never been saved. Not found is normal, not an error.
    /// </summary>
    Task<CustomerDocument?> GetAsync(string customerId, CancellationToken ct);

    /// <summary>
    /// Inserts the document if the customer is new, otherwise replaces the existing one.
    /// It does no stale check; the service decides that before calling.
    /// </summary>
    Task UpsertAsync(CustomerDocument document, CancellationToken ct);
}
