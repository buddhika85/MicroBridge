using MicroBridge.Contracts;

namespace MicroBridge.Intake;

public interface IEventPublisher
{
    Task PublishAsync<T>(IntegrationEvent<T> integrationEvent, CancellationToken cancellationToken);
}