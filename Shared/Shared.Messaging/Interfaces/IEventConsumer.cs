namespace Shared.Messaging.Interfaces;

public interface IEventConsumer
{
    Task ConsumeAsync<T>(
        string queue,
        Func<T, Task> callback,
        CancellationToken cancellationToken);
}