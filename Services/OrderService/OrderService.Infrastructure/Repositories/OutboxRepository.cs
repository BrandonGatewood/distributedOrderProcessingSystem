using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.Data;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace OrderService.Infrastructure.Repositories;

public class OutboxRepository(OrderDbContext context): IOutboxRepository
{
    private readonly OrderDbContext _context = context;

   public async Task<OutboxMessage?> GetNextUnpublishedMessageAsync(
        DateTime currentTime,
        CancellationToken cancellationToken)
    {
        return await _context.OutboxMessages
            .FromSqlInterpolated($"""
                SELECT *
                FROM "OutboxMessages"
                WHERE "PublishedAt" IS NULL
                AND "DeadLetteredAt" IS NULL
                AND ("NextAttemptAt" IS NULL
                    OR "NextAttemptAt" <= {currentTime})
                ORDER BY "CreatedAt", "Id"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> MarkAsPublishedAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        int rowsUpdated = await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    m => m.PublishedAt,
                    DateTime.UtcNow),
                cancellationToken);
        return rowsUpdated == 1;
    }

    public async Task<bool> ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken)
    {
        int rowsUpdated = await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null &&
                m.AttemptCount == attemptCount - 1)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(m => m.AttemptCount, attemptCount)
                    .SetProperty(m => m.NextAttemptAt, nextAttemptAt)
                    .SetProperty(m => m.LastError, error),
                cancellationToken);
        
        return rowsUpdated == 1;
    }

    public async Task<bool> MarkAsDeadLetterAsync(
        Guid messageId,
        int attemptCount,
        DateTime deadLetteredAt,
        string error,
        CancellationToken cancellationToken)
    {
        int rowsUpdated = await _context.OutboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.PublishedAt == null &&
                m.DeadLetteredAt == null &&
                m.AttemptCount == attemptCount - 1)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(m => m.AttemptCount, attemptCount)
                    .SetProperty(m => m.DeadLetteredAt, deadLetteredAt)
                    .SetProperty(m => m.LastError, error),
                cancellationToken);

        return rowsUpdated == 1;
    } 
}