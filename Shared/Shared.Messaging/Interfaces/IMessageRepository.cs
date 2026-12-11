using Shared.Messaging.Entities;

namespace Shared.Messaging.Interfaces;

public interface IMessageRepository
{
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