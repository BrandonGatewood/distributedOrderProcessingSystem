using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces;

public interface IInventoryRepository
{
    Task<InventoryProcessingResult> TryReserveOrderAsync(Guid messageId, IEnumerable<InventoryItem> items, CancellationToken cancellationToken);
}