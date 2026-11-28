using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public class InventoryRepository(InventoryDbContext context) : IInventoryRepository
{
    private readonly InventoryDbContext _context = context;

    public async Task<InventoryProcessingResult> TryReserveOrderAsync(Guid messageId, IEnumerable<InventoryItem> items, CancellationToken cancellationToken)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            // Idempotency check: if the message has already been processed, skip inventory procssesing.
            var inserted = await _context.Database
            .ExecuteSqlInterpolatedAsync($@"
                INSERT INTO ""InboxMessages""
                    (""MessageId"", ""MessageType"", ""ProcessedAt"")
                VALUES
                    ({messageId}, {"OrderCreatedEvent"}, {DateTime.UtcNow})
                ON CONFLICT (""MessageId"") DO NOTHING;
            ");

            // Message already processed
            if (inserted == 0)
            {
                await transaction.CommitAsync(cancellationToken);
                return new InventoryProcessingResult
                {
                    Status = InventoryProcessingStatus.AlreadyProcessed,
                    ProductId = null,
                    RequestedQuantity = null,
                    AvailableQuantity = null
                };
            }

            // Always lock products in the same order.
            var orderedItems = items
                .OrderBy(x => x.ProductId)
                .ToList();

            foreach (var item in orderedItems)
            {
                var inventory = await _context.InventoryItems
                    .FromSqlInterpolated($"""
                        SELECT *
                        FROM "InventoryItems"
                        WHERE "ProductId" = {item.ProductId}
                        FOR UPDATE
                        """)
                    .SingleOrDefaultAsync(cancellationToken);

                // Product doesn't exist.
                if (inventory is null)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return new InventoryProcessingResult
                    {
                        Status = InventoryProcessingStatus.ProductNotFound,
                        ProductId = item.ProductId,
                        RequestedQuantity = null,
                        AvailableQuantity = null
                    };
                }

                // Not enough inventory.
                if (inventory.Quantity < item.Quantity)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    
                    return new InventoryProcessingResult
                    {
                        Status = InventoryProcessingStatus.InsufficientInventory,
                        ProductId = item.ProductId,
                        RequestedQuantity = item.Quantity,
                        AvailableQuantity = inventory.Quantity 
                    }; 
                }

                // Reserve the inventory.
                inventory.Quantity -= item.Quantity;
            }

            // Persist all inventory changes.
            await _context.SaveChangesAsync(cancellationToken);

            // Make all changes permanent.
            await transaction.CommitAsync(cancellationToken);

            return new InventoryProcessingResult
            {
                    Status = InventoryProcessingStatus.Reserved,
                    ProductId = null,
                    RequestedQuantity = null,
                    AvailableQuantity = null
            }; 
        });
    } 
}