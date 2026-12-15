using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Inventory.Infrastructure.Repositories;

public class InboxRepository(InventoryDbContext context): IInboxRepository
{
    private readonly InventoryDbContext _context = context;

    public async Task<InboxMessage?> GetNextUnprocessedMessageAsync(
        DateTime currentTime,
        CancellationToken cancellationToken)
    {
        return await _context.InboxMessages
            .FromSqlInterpolated($"""
                SELECT *
                FROM "InboxMessages"
                WHERE "ProcessedAt" IS NULL
                AND "DeadLetteredAt" IS NULL
                AND ("NextAttemptAt" IS NULL
                    OR "NextAttemptAt" <= {currentTime})
                ORDER BY "ReceivedAt", "Id"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> MarkAsProcessedAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        int affectedRows = await _context.InboxMessages
            .Where(x =>
                x.Id == messageId &&
                x.ProcessedAt == null &&
                x.DeadLetteredAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.ProcessedAt, DateTime.UtcNow),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task<bool> TryAddAsync(
        InboxMessage message,
        CancellationToken cancellationToken)
    {
        var inserted = await _context.Database
            .ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "InboxMessages"
                    ("Id", "Type", "Payload", "ReceivedAt",
                    "ProcessedAt", "AttemptCount", "NextAttemptAt",
                    "LastError", "DeadLetteredAt")
                VALUES
                    ({message.Id}, {message.Type}, {message.Payload},
                        {message.ReceivedAt}, {message.ProcessedAt},
                        {message.AttemptCount}, {message.NextAttemptAt},
                        {message.LastError}, {message.DeadLetteredAt})
                ON CONFLICT ("Id") DO NOTHING;
            """,
            cancellationToken);

        return inserted > 0; 
    }

    public async Task<bool> ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken)
    {
        int rowsUpdated = await _context.InboxMessages
            .Where(x =>
                x.Id == messageId &&
                x.ProcessedAt == null &&
                x.DeadLetteredAt == null &&
                x.AttemptCount == attemptCount - 1)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.AttemptCount, attemptCount)
                    .SetProperty(x => x.NextAttemptAt, nextAttemptAt)
                    .SetProperty(x => x.LastError, error),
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
        int rowsUpdated = await _context.InboxMessages
            .Where(x =>
                x.Id == messageId &&
                x.ProcessedAt == null &&
                x.DeadLetteredAt == null &&
                x.AttemptCount == attemptCount - 1)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.AttemptCount, attemptCount)
                    .SetProperty(x => x.DeadLetteredAt, deadLetteredAt)
                    .SetProperty(x => x.LastError, error),
                cancellationToken);

        return rowsUpdated == 1;
    } 
}