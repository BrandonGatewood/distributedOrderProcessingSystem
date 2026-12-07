namespace Shared.Contracts.Events;

public class InventoryReservedEvent 
{
    public required Guid OrderId { get; init; }
}