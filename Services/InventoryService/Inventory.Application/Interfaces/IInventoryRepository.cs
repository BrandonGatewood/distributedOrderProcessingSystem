using Inventory.Application.Models;
using Inventory.Domain.Entities;

namespace Inventory.Application.Interfaces;

public interface IInventoryRepository
{
    Task<InventoryProcessingResult> TryReserveOrderAsync(
        IEnumerable<InventoryReservationItem> items,
        CancellationToken cancellationToken);
}