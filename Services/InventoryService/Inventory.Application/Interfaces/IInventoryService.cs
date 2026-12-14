using Inventory.Domain.Entities;
using Shared.Contracts.Events;

namespace Inventory.Application.Interfaces;

public interface IInventoryService
{
    Task<InventoryProcessingResult> ProcessInventoryAsync(
        OrderCreatedEvent order,
        CancellationToken cancellationToken);
} 