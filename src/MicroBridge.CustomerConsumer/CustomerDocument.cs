namespace MicroBridge.CustomerConsumer;

/// <summary>
/// Latest known state of one customer. Id and the Cosmos partition key are both the CustomerId.
/// </summary>
public sealed record CustomerDocument(
    string Id,
    string CustomerId,
    string FullName,
    string? Phone,
    string? Email,
    Guid LastMessageId,
    DateTimeOffset LastOccurredAtUtc
);
