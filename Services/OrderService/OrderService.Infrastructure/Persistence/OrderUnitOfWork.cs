using OrderService.Infrastructure.Data;
using Shared.Messaging.Interfaces;

namespace OrderService.Infrastructure.Persistence;

public class OrderUnitOfWork(
    OrderDbContext dbContext) : IUnitOfWork
{
    public async Task<ITransactionScope> BeginTransactionAsync(
        CancellationToken cancellationToken)
    {
        var transaction =
            await dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        return new OrderTransactionScope(transaction);
    }
}