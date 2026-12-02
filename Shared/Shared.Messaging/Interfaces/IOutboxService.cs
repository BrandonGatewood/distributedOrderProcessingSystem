namespace Shared.Messaging.Interfaces;

public interface IOutboxService
{
    Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken);
}