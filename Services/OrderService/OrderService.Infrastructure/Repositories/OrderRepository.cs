using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.Interfaces;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Data;
using Shared.Messaging.Entities;

namespace OrderService.Infrastructure.Repositories;

public class OrderRepository(OrderDbContext context, ILogger<OrderRepository> logger) : IOrderRepository
{
    private readonly OrderDbContext _context = context;
    private readonly ILogger<OrderRepository> _logger = logger;

    public async Task AddWithOutboxMessageAsync(Order order, OutboxMessage outboxMessage)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                await _context.Orders.AddAsync(order);
                await _context.OutboxMessages.AddAsync(outboxMessage);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to persist order {OrderId} and outbox message {OutboxMessageId}.",
                    order.Id,
                    outboxMessage.Id);

                try
                {
                    await transaction.RollbackAsync();
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(
                        rollbackEx,
                        "Failed to rollback transaction for order {OrderId}.",
                        order.Id);
                }

                throw;
            }
        }); 
    }

    public async Task<Order?> GetByIdAsync(Guid orderId)
    {
        return await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId);
    }

    public async Task<bool> UpdateStatusAsync(Guid orderId, OrderStatus status)
    {
       var rowsAffected = await _context.Orders
        .Where(o => o.Id == orderId && o.Status == OrderStatus.Pending)
        .ExecuteUpdateAsync(setters =>
            setters.SetProperty(
                o => o.Status,
                status));

        return rowsAffected > 0; 
    }
}