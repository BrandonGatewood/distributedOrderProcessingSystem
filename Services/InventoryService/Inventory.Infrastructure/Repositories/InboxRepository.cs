using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Inventory.Infrastructure.Repositories;

public class InboxRepository(InventoryDbContext context): IInboxRepository
{
    private readonly InventoryDbContext _context = context;

    public async Task<List<InboxMessage>> GetUnprocessedMessagesAsync(
        int batchSize,
        DateTime currentTime,
        CancellationToken cancellationToken)
    {
        return await _context.InboxMessages
            .AsNoTracking()
            .Where(m =>
                m.ProcessedAt == null &&
                m.DeadLetteredAt == null &&
                (m.NextAttemptAt == null ||
                 m.NextAttemptAt <= currentTime))
            .OrderBy(m => m.ReceivedAt)
            .ThenBy(m => m.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsProcessedAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        await _context.InboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.ProcessedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    m => m.ProcessedAt,
                    DateTime.UtcNow),
                cancellationToken);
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

    public async Task ScheduleRetryAsync(
        Guid messageId,
        int attemptCount,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken)
    {
        await _context.InboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.ProcessedAt == null &&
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
        await _context.InboxMessages
            .Where(m =>
                m.Id == messageId &&
                m.ProcessedAt == null &&
                m.DeadLetteredAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.AttemptCount, attemptCount)
                .SetProperty(m => m.DeadLetteredAt, deadLetteredAt)
                .SetProperty(m => m.LastError, error),
                cancellationToken);
    } 
}