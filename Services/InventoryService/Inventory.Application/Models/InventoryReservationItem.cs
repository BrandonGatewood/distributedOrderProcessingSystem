namespace Inventory.Application.Models;

public record InventoryReservationItem(
    Guid ProductId,
    int Quantity);