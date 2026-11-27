namespace MicroBridge.Contracts;

// EventTypes, EventSources and MessagePropertyKeys replace the magic strings.

public static class EventTypes
{
    public const string CustomerUpdated = "customer-updated";
    public const string IncidentCreated = "incident-created";
    public const string IncidentEscalated = "incident-escalated";
}

public static class EventSources
{
    public const string D365 = "d365";
    public const string ServiceNow = "servicenow";
    public const string DurableOrchestrator = "durable-orchestrator";
}

public static class MessagePropertyKeys
{
    public const string EventType = "eventType";
    public const string MessageId = "messageId";
    public const string OperationId = "operationId";
}
