namespace Inventory.Domain.Enums;

public enum InventoryProcessingStatus 
{
    Reserved,
    AlreadyProcessed,
    ProductNotFound,
    InsufficientInventory
}