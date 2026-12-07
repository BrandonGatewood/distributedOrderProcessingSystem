using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Shared.Contracts.Events;
using Shared.Messaging.Constants;
using Shared.Messaging.Interfaces;

namespace Inventory.Worker;

public class InventoryEventWorker(ILogger<InventoryEventWorker> logger, IEventConsumer eventConsumer, IServiceScopeFactory serviceScopeFactory) : BackgroundService
{
    private readonly ILogger<InventoryEventWorker> _logger = logger;
    private readonly IEventConsumer _eventConsumer = eventConsumer;
    private readonly IServiceScopeFactory _serviceScopeFactory = serviceScopeFactory;

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Inventory worker starting...");
        
        await _eventConsumer.ConsumeAsync<OrderCreatedEvent>(
            exchange: RabbitMqConstants.OrderExchange,
            queue: RabbitMqConstants.InventoryOrderCreatedQueue,
            routingKey: RabbitMqConstants.OrderCreatedRoutingKey,
            message: default!,
            callback: async orderCreated =>
            {
                _logger.LogInformation(
                    "Processing inventory for order {OrderId}",
                    orderCreated.OrderId
                );

                using var scope = _serviceScopeFactory.CreateScope();
                var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryService>();
                var eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

                InventoryProcessingResult result = await inventoryService.ProcessInventoryAsync(orderCreated, cancellationToken);

                switch (result.Status)
                {
                    case InventoryProcessingStatus.Reserved:
                        _logger.LogInformation(
                            "Inventory successfully reserved for order {OrderId}",
                            orderCreated.OrderId);

                        await eventPublisher.PublishAsync(
                            RabbitMqConstants.InventoryExchange,
                            RabbitMqConstants.InventoryReservedRoutingKey,
                            new InventoryReservedEvent
                            {
                                OrderId = orderCreated.OrderId
                            });

                        _logger.LogInformation(
                            "Published InventoryReservedEvent for order {OrderId}",
                            orderCreated.OrderId);

                        break;

                    case InventoryProcessingStatus.AlreadyProcessed:
                        _logger.LogInformation(
                            "Ignoring duplicate OrderCreatedEvent for order {OrderId}",
                            orderCreated.OrderId);

                        break;

                    case InventoryProcessingStatus.ProductNotFound:
                        _logger.LogWarning(
                            "Inventory reservation failed for order {OrderId}: Product {ProductId} does not exist",
                            orderCreated.OrderId,
                            result.ProductId);

                        await eventPublisher.PublishAsync(
                            RabbitMqConstants.InventoryExchange,
                            RabbitMqConstants.InventoryFailedRoutingKey,
                            new InventoryFailedEvent
                            {
                                OrderId = orderCreated.OrderId,
                                Reason = $"Product {result.ProductId} does not exist"
                            });

                        _logger.LogInformation(
                            "Published InventoryFailedEvent for order {OrderId}",
                            orderCreated.OrderId);

                        break;

                    case InventoryProcessingStatus.InsufficientInventory:

                        _logger.LogWarning(
                            "Inventory reservation failed for order {OrderId}: Product {ProductId} requested quantity {RequestedQuantity}, available quantity {AvailableQuantity}",
                            orderCreated.OrderId,
                            result.ProductId,
                            result.RequestedQuantity,
                            result.AvailableQuantity);

                        await eventPublisher.PublishAsync(
                            RabbitMqConstants.InventoryExchange,
                            RabbitMqConstants.InventoryFailedRoutingKey,
                            new InventoryFailedEvent
                            {
                                OrderId = orderCreated.OrderId,
                                Reason = $"Insufficient inventory for product {result.ProductId}"
                            });

                        _logger.LogInformation(
                            "Published InventoryFailedEvent for order {OrderId}",
                            orderCreated.OrderId);

                        break;
                }
            },
            cancellationToken: cancellationToken 
        );
    }
}
