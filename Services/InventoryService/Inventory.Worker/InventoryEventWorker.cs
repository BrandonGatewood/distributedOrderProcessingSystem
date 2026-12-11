using System.Text.Json;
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
        
        await _eventConsumer.ConsumeAsync(
            queue: RabbitMqConstants.InventoryOrderCreatedQueue,
            callback: async payload =>
            {
                await using var scope =
                    _serviceScopeFactory.CreateAsyncScope();

                var inboxService =
                    scope.ServiceProvider.GetRequiredService<IInboxService>();

                var orderCreatedEvent =
                    JsonSerializer.Deserialize<OrderCreatedEvent>(payload) 
                        ?? throw new JsonException("Invalid OrderCreatedEvent payload.");

                await inboxService.SaveMessageAsync(
                    orderCreatedEvent.MessageId,
                    payload,
                    cancellationToken);

                _logger.LogInformation(
                    "Added OrderCreatedEvent {MessageId} to inbox for order {OrderId}",
                    orderCreatedEvent.MessageId,
                    orderCreatedEvent.OrderId);
            },
            cancellationToken: cancellationToken 
        );
    }
}
