using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IOutboxRepository : IMessageRepository
{
    Task<OutboxMessage?> GetNextUnpublishedMessageAsync(
        DateTime currentTime,
        CancellationToken cancellationToken);

    Task<bool> MarkAsPublishedAsync(
        Guid messageId,
        CancellationToken cancellationToken);
}