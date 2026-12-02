using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.Data;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace OrderService.Infrastructure.Repositories;

public class OutboxRepository(OrderDbContext context): IOutboxRepository
{
    private readonly OrderDbContext _context = context;

   public async Task<List<OutboxMessage>> GetUnpublishedMessagesAsync(
        int batchSize,
        DateTime currentTime,
        CancellationToken cancellationToken)
    {
        return await _context.OutboxMessages
            .AsNoTracking()
            .Where(m =>
                m.PublishedAt == null &&
                m.DeadLetteredAt == null &&
                (m.NextAttemptAt == null ||
                 m.NextAttemptAt <= currentTime))
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsPublishedAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    m => m.PublishedAt,
                    DateTime.UtcNow),
                cancellationToken);
    }

    public async Task ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken)
    {
        await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.AttemptCount, attemptCount)
                .SetProperty(m => m.NextAttemptAt, nextAttemptAt)
                .SetProperty(m => m.LastError, error),
                cancellationToken);
    }

    public async Task MarkAsDeadLetterAsync(
        Guid messageId,
        int attemptCount,
        DateTime deadLetteredAt,
        string error,
        CancellationToken cancellationToken)
    {
        await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.AttemptCount, attemptCount)
                .SetProperty(m => m.DeadLetteredAt, deadLetteredAt)
                .SetProperty(m => m.LastError, error),
                cancellationToken);
    } 
}