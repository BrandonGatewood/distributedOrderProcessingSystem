using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IOutboxRepository : IMessageRepository
{
    Task<List<OutboxMessage>> GetUnpublishedMessagesAsync(
        int batchSize, 
        DateTime currentTime,
        CancellationToken cancellationToken);

    Task MarkAsPublishedAsync(
        Guid messageId,
        CancellationToken cancellationToken);
}