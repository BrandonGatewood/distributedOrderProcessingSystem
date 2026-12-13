using Inventory.Application.Interfaces;
using Inventory.Application.Models;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Shared.Contracts.Events;
using Shared.Messaging.Interfaces;

namespace Inventory.Application.Services;

public class InventoryService(
    IInventoryRepository inventoryRepository)
    : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository = inventoryRepository;
    
    public async Task<InventoryProcessingResult> ProcessInventoryAsync(
        OrderCreatedEvent order,
        CancellationToken cancellationToken)
    {
        var items = order.Items
            .Select(x => new InventoryReservationItem(
                x.ProductId,
                x.Quantity))
            .ToList();

        if (items.Count == 0)
        {
            throw new ArgumentException(
                "Cannot process an order without items.",
                nameof(order));
        }

        if (items.Any(x => x.Quantity <= 0))
        {
            throw new ArgumentException(
                "All order quantities must be greater than zero.",
                nameof(order));
        } 

        return await _inventoryRepository.TryReserveOrderAsync(
            items,
            cancellationToken);
    } 
}