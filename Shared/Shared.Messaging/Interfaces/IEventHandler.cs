namespace Shared.Messaging.Interfaces;

public interface IEventHandler
{
    Task HandleAsync(
        string type,
        string payload,
        CancellationToken cancellationToken);
}