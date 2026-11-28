using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using Shared.Messaging.Entities;

namespace OrderService.Application.Interfaces;

public interface IOrderRepository
{
    Task AddWithOutboxMessageAsync(Order order, OutboxMessage outboxMessage);
    Task<Order?> GetByIdAsync(Guid orderId);
    Task<bool> UpdateStatusAsync(Guid orderId, OrderStatus status);
}