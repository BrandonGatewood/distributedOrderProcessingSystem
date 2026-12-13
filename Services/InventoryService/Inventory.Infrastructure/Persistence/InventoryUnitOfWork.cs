using Inventory.Infrastructure.Data;
using Shared.Messaging.Interfaces;

namespace Inventory.Infrastructure.Persistence;

public class InventoryUnitOfWork(
    InventoryDbContext dbContext) : IUnitOfWork
{
    public async Task<ITransactionScope> BeginTransactionAsync(
        CancellationToken cancellationToken)
    {
        var transaction =
            await dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        return new InventoryTransactionScope(transaction);
    }
}