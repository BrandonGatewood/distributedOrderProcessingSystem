using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public class InventoryProcessingResult
{
    public required InventoryProcessingStatus Status { get; init; }

    public required Guid? ProductId { get; init; }

    public required int? RequestedQuantity { get; init; }

    public required int? AvailableQuantity { get; init; }
}