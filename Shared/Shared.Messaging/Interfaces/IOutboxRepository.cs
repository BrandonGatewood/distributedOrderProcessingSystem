using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IOutboxRepository
{
    Task<List<OutboxMessage>> GetUnpublishedMessagesAsync(
        int batchSize, 
        DateTime currentTime);

    Task MarkAsPublishedAsync(Guid messageId);

    Task ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error);

    Task MarkAsDeadLetterAsync(
        Guid messageId,
        int attemptCount,
        DateTime deadLetteredAt,
        string error);
}