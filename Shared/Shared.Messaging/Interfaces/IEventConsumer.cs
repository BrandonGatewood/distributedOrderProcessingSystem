namespace Shared.Messaging.Interfaces;

public interface IEventConsumer
{
    Task ConsumeAsync(
        string queue,
        Func<string, Task> callback,
        CancellationToken cancellationToken);
}