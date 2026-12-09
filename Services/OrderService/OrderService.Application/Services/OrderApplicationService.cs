using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Requests;
using OrderService.Application.DTOs.Responses;
using OrderService.Application.Interfaces;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using Shared.Contracts.Events;
using Shared.Messaging.Constants;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace OrderService.Application.Services;

public class OrderApplicationService(ILogger<OrderApplicationService> logger, IOrderRepository orderRepository, IEventPublisher eventPublisher) : IOrderApplicationService 
{
    private readonly ILogger<OrderApplicationService> _logger = logger;
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IEventPublisher _eventPublisher = eventPublisher;
    public async Task<CreateOrderResponse> CreateOrderAsync(CreateOrderRequest request)
    {
        Guid orderId = Guid.NewGuid();
        Guid messageId = Guid.NewGuid();

        // Create a new order with the provided order items
        var orderItems = request.OrderItems.Select(i => new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity
        }).ToList();

        var order = new Order
        {
            Id = orderId,
            UserId = request.UserId,
            OrderItems = orderItems,
            TotalAmount = orderItems.Sum(i => i.LineTotal),
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        // create event
        var orderCreatedEvent = new OrderCreatedEvent
        {
            MessageId = messageId,
            OrderId = order.Id,
            UserId = order.UserId,
            Items = order.OrderItems.Select(i => new OrderItemEvent
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity
            }).ToList()
        };

        // create outbox message
        var outboxMessage = new OutboxMessage
        {
            Id = messageId,
            Type = nameof(OrderCreatedEvent),
            Payload = JsonSerializer.Serialize(orderCreatedEvent),
            CreatedAt = DateTime.UtcNow,
            PublishedAt = null,
            AttemptCount = 0,
            NextAttemptAt = null,
            LastError = null,
            DeadLetteredAt = null
        };

        // save order and outbox message to db
        await _orderRepository.AddWithOutboxMessageAsync(order, outboxMessage);

        return new CreateOrderResponse
        {
            Id = order.Id,
            OrderItems = order.OrderItems.Select(i => new CreateOrderItemsResponse
            {
                ProductName = i.ProductName,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity
            }).ToList(),
            TotalPrice = order.TotalAmount,
            Status = order.Status.ToString(),
            CreatedAt = order.CreatedAt
        };
    }

    public async Task<GetOrderStatusResponse?> GetOrderStatusAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);

        if (order is null)
            return null;

        return new GetOrderStatusResponse
        {
            OrderId = order.Id,
            Status = order.Status.ToString()
        };
    }

    public async Task CancelOrderAsync(Guid orderId)
    {
        var updated = await _orderRepository.UpdateStatusAsync(orderId, OrderStatus.Cancelled);

        if (!updated)
        {
            _logger.LogWarning(
                "Order {OrderId} was not completed because it was not pending.",
                orderId);
        }
    }

    public async Task CompleteOrderAsync(Guid orderId)
    {
        var updated = await _orderRepository.UpdateStatusAsync(orderId, OrderStatus.Completed);

        if (!updated)
        {
            _logger.LogWarning(
                "Order {OrderId} was not completed because it was not pending.",
                orderId);
        }
    }
}
