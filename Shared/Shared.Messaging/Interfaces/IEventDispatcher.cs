namespace Shared.Messaging.Interfaces;

public interface IEventDispatcher
{
    Task DispatchAsync(
        string type,
        string payload,
        CancellationToken cancellationToken);
}