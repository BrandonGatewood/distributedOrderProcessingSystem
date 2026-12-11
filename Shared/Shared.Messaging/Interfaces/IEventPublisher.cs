namespace Shared.Messaging.Interfaces;

public interface IEventPublisher
{
    Task PublishAsync(
        string exchange,
        string routingKey,
        string payload,
        CancellationToken cancellationToken);
}