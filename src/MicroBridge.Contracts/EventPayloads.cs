namespace MicroBridge.Contracts;

/// <summary>
/// Payload emitted by simulated D365 when a customer record changes.
/// Phone and Email are nullable because customer contact fields may be omitted in D365.
/// No Inheritance - Sealed
/// </summary>
public sealed record CustomerUpdatedPayload(
    string CustomerId,
    string FullName,
    string? Phone,
    string? Email
);

/// <summary>
/// Payload emitted by simulated ServiceNow when a new support incident is logged.
/// No Inheritance - Sealed
/// </summary>
public sealed record IncidentCreatedPayload(
    string IncidentId,
    string ShortDescription,
    string Priority,
    string CustomerId
);