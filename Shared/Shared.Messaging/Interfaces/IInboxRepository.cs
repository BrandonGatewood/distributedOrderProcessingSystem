using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IInboxRepository : IMessageRepository
{
    Task<InboxMessage?> GetNextUnprocessedMessageAsync(
        DateTime currentTime,
        CancellationToken cancellationToken);

    Task<bool> MarkAsProcessedAsync(
        Guid messageId,
        CancellationToken cancellationToken);

    Task<bool> TryAddAsync(
        InboxMessage message,
        CancellationToken cancellationToken);

}