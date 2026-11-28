using FluentAssertions;
using MicroBridge.Contracts;
using MicroBridge.CustomerConsumer;
using Moq;
using Xunit;

namespace MicroBridge.UnitTests;

public sealed class CustomerConsumerServiceTests
{
    private static readonly DateTimeOffset EventTime = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private static IntegrationEvent<CustomerUpdatedPayload> NewEvent() =>
        new(
            MessageId: Guid.NewGuid(),
            EventType: EventTypes.CustomerUpdated,
            Version: IntegrationEventFactory.CurrentVersion,
            Source: EventSources.D365,
            OccurredAtUtc: EventTime,
            Payload: new CustomerUpdatedPayload("C1", "Alice Perera", "+94771234567", "alice@example.com"));

    private static CustomerDocument StoredAt(DateTimeOffset occurredAtUtc) =>
        new("C1", "C1", "Old Name", null, null, Guid.NewGuid(), occurredAtUtc);

    [Fact]
    public async Task HandleAsync_NoStoredDocument_UpsertsMappedDocument()
    {
        var store = new Mock<ICustomerStore>();
        store.Setup(s => s.GetAsync("C1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerDocument?)null);
        var service = new CustomerConsumerService(store.Object);
        var evt = NewEvent();

        var result = await service.HandleAsync(evt, CancellationToken.None);

        result.Should().Be(ConsumeResult.Upserted);
        store.Verify(s => s.UpsertAsync(
            It.Is<CustomerDocument>(d =>
                d.Id == "C1" &&
                d.CustomerId == "C1" &&
                d.FullName == "Alice Perera" &&
                d.Phone == "+94771234567" &&
                d.Email == "alice@example.com" &&
                d.LastMessageId == evt.MessageId &&
                d.LastOccurredAtUtc == evt.OccurredAtUtc),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_StoredDocumentOlderThanEvent_Upserts()
    {
        var store = new Mock<ICustomerStore>();
        store.Setup(s => s.GetAsync("C1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(StoredAt(EventTime.AddMinutes(-5)));
        var service = new CustomerConsumerService(store.Object);

        var result = await service.HandleAsync(NewEvent(), CancellationToken.None);

        result.Should().Be(ConsumeResult.Upserted);
        store.Verify(s => s.UpsertAsync(It.IsAny<CustomerDocument>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_StoredDocumentNewerThanEvent_SkipsAsStale()
    {
        var store = new Mock<ICustomerStore>();
        store.Setup(s => s.GetAsync("C1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(StoredAt(EventTime.AddMinutes(5)));
        var service = new CustomerConsumerService(store.Object);

        var result = await service.HandleAsync(NewEvent(), CancellationToken.None);

        result.Should().Be(ConsumeResult.SkippedStale);
        store.Verify(s => s.UpsertAsync(It.IsAny<CustomerDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_SameEventReplayed_SkipsAsStale()
    {
        var store = new Mock<ICustomerStore>();
        store.Setup(s => s.GetAsync("C1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(StoredAt(EventTime));
        var service = new CustomerConsumerService(store.Object);

        var result = await service.HandleAsync(NewEvent(), CancellationToken.None);

        result.Should().Be(ConsumeResult.SkippedStale);
        store.Verify(s => s.UpsertAsync(It.IsAny<CustomerDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
