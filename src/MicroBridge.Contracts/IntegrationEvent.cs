using System.Text.Json;

namespace MicroBridge.Contracts;



/// <summary>
/// Shared outer envelope serialized as the Service Bus message body.
/// Note: Service Bus topic subscriptions do NOT inspect this JSON body—they filter
/// on <see cref="MessagePropertyKeys.EventType"/> copied into ServiceBusMessage.ApplicationProperties.
/// </summary>
public sealed record IntegrationEvent<T>(
    Guid MessageId,
    string EventType,
    string Version,
    string Source,
    DateTimeOffset OccurredAtUtc,
    T Payload
);

public static class IntegrationEventFactory
{
    public const string CurrentVersion = "1.0";

    /// <summary>
    /// Enforces camelCase serialization to match the spec's JSON contract.
    /// Contract Consistency: Both producer to SB (Intake Azure Function / Web Hook Fake Data Posted To) 
    /// and consumers (Customer Consumer Azure Function...) 
    /// are guaranteed to use the exact same camelCase and case-insensitive matching rules.
    /// </summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Creates an event envelope stamped with a new GUID and zero-offset UTC timestamp.
    /// </summary>
    public static IntegrationEvent<T> Create<T>(string eventType, string source, T payload) =>
        new(
            MessageId: Guid.NewGuid(),
            EventType: eventType,
            Version: CurrentVersion,
            Source: source,
            OccurredAtUtc: DateTimeOffset.UtcNow,
            Payload: payload
        );
}