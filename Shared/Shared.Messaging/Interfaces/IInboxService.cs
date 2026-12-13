namespace Shared.Messaging.Interfaces;

public interface IInboxService
{
    Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken);
}