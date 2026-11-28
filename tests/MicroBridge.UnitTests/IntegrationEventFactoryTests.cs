using FluentAssertions;
using MicroBridge.Contracts;
using Xunit;

namespace MicroBridge.UnitTests;

public sealed class IntegrationEventFactoryTests
{
    [Fact]
    public void Create_ReturnsEnvelopeWithExpectedFields()
    {
        var payload = new CustomerUpdatedPayload("C1", "Alice", null, null);

        var evt = IntegrationEventFactory.Create(EventTypes.CustomerUpdated, EventSources.D365, payload);

        evt.MessageId.Should().NotBe(Guid.Empty);
        evt.Version.Should().Be(IntegrationEventFactory.CurrentVersion);
        evt.EventType.Should().Be(EventTypes.CustomerUpdated);
        evt.Source.Should().Be(EventSources.D365);
        evt.Payload.Should().Be(payload);
        evt.OccurredAtUtc.Offset.Should().Be(TimeSpan.Zero);
        evt.OccurredAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }
}
