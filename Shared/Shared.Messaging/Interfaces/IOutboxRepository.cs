using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IOutboxRepository
{
    Task<List<OutboxMessage>> GetUnpublishedMessagesAsync(
        int batchSize, 
        DateTime currentTime,
        CancellationToken cancellationToken);

    Task MarkAsPublishedAsync(
        Guid messageId,
        CancellationToken cancellationToken);

    Task ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken);

    Task MarkAsDeadLetterAsync(
        Guid messageId,
        int attemptCount,
        DateTime deadLetteredAt,
        string error,
        CancellationToken cancellationToken);
}