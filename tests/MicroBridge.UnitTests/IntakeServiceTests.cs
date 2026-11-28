using FluentAssertions;
using MicroBridge.Contracts;
using MicroBridge.Intake;
using Moq;
using Xunit;

namespace MicroBridge.UnitTests;

public sealed class IntakeServiceTests
{
    [Fact]
    public async Task HandleCustomerUpdatedAsync_ValidPayload_ReturnsAcceptedAndPublishesOnce()
    {
        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(p => p.PublishAsync(It.IsAny<IntegrationEvent<CustomerUpdatedPayload>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var service = new IntakeService(publisher.Object);
        var payload = new CustomerUpdatedPayload("C1", "Alice", null, "alice@example.com");

        var result = await service.HandleCustomerUpdatedAsync(payload, CancellationToken.None);

        result.Should().BeOfType<IntakeResult.Accepted>();
        var accepted = (IntakeResult.Accepted)result;
        accepted.MessageId.Should().NotBe(Guid.Empty);
        publisher.Verify(
            p => p.PublishAsync(
                It.Is<IntegrationEvent<CustomerUpdatedPayload>>(e =>
                    e.EventType == EventTypes.CustomerUpdated &&
                    e.Source == EventSources.D365 &&
                    e.Payload == payload),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleCustomerUpdatedAsync_EmptyCustomerId_ReturnsValidationFailedAndDoesNotPublish()
    {
        var publisher = new Mock<IEventPublisher>();
        var service = new IntakeService(publisher.Object);
        var payload = new CustomerUpdatedPayload("", "Alice", null, null);

        var result = await service.HandleCustomerUpdatedAsync(payload, CancellationToken.None);

        result.Should().BeOfType<IntakeResult.ValidationFailed>();
        var failed = (IntakeResult.ValidationFailed)result;
        failed.Errors.Should().NotBeEmpty();
        publisher.Verify(
            p => p.PublishAsync(It.IsAny<IntegrationEvent<CustomerUpdatedPayload>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleIncidentCreatedAsync_ValidPayload_ReturnsAcceptedAndPublishesOnce()
    {
        var publisher = new Mock<IEventPublisher>();
        publisher
            .Setup(p => p.PublishAsync(It.IsAny<IntegrationEvent<IncidentCreatedPayload>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var service = new IntakeService(publisher.Object);
        var payload = new IncidentCreatedPayload("INC001", "Login failure", "High", "C1");

        var result = await service.HandleIncidentCreatedAsync(payload, CancellationToken.None);

        result.Should().BeOfType<IntakeResult.Accepted>();
        publisher.Verify(
            p => p.PublishAsync(
                It.Is<IntegrationEvent<IncidentCreatedPayload>>(e =>
                    e.EventType == EventTypes.IncidentCreated &&
                    e.Source == EventSources.ServiceNow),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
