using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IMessageRepository
{
    Task<bool> ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken);

    Task<bool> MarkAsDeadLetterAsync(
        Guid messageId,
        int attemptCount,
        DateTime deadLetteredAt,
        string error,
        CancellationToken cancellationToken);
}