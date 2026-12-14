using Shared.Messaging.Interfaces;
using Shared.Contracts.Events;
using Inventory.Application.Interfaces;
using System.Text.Json;

namespace Inventory.Infrastructure.Messaging;

public class InventoryEventHandler(
    IInventoryService inventoryService)
    : IEventHandler
{
    private readonly IInventoryService _inventoryService = inventoryService;

    public async Task HandleAsync(
        string type,
        string payload,
        CancellationToken cancellationToken)
    {
        switch (type)
        {
            case nameof(OrderCreatedEvent):
            {
                var orderCreatedEvent =
                    JsonSerializer.Deserialize<OrderCreatedEvent>(payload)
                    ?? throw new JsonException(
                        "Failed to deserialize OrderCreatedEvent.");

                await _inventoryService.ProcessInventoryAsync(
                    orderCreatedEvent, 
                    cancellationToken);

            /*
                Future enhancement:
                Save the resulting inventory event to the outbox here,
                using the same scoped DbContext and transaction.
            */

                break;
            }

            default:
                throw new NotSupportedException(
                    $"Unsupported inbox event type: {type}");
        }
    }
}