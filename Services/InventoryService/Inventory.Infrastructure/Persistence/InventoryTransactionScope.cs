using Microsoft.EntityFrameworkCore.Storage;
using Shared.Messaging.Interfaces;

namespace Inventory.Infrastructure.Persistence;

public class InventoryTransactionScope(
    IDbContextTransaction transaction) : ITransactionScope
{
    private readonly IDbContextTransaction _transaction = transaction;
    private bool _committed;

    public async Task CommitAsync(
        CancellationToken cancellationToken)
    {
        await _transaction.CommitAsync(cancellationToken);
        _committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_committed)
            {
                await _transaction.RollbackAsync(
                    CancellationToken.None);
            }
        }
        finally
        {
            await _transaction.DisposeAsync();
            GC.SuppressFinalize(this);
        }
    }
}