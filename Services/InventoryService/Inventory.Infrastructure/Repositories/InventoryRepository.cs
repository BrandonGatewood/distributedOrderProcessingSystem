using Inventory.Application.Interfaces;
using Inventory.Application.Models;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public class InventoryRepository(InventoryDbContext context) : IInventoryRepository
{
    private readonly InventoryDbContext _context = context;

    public async Task<InventoryProcessingResult> TryReserveOrderAsync(
        IEnumerable<InventoryReservationItem> items,
        CancellationToken cancellationToken)
    {
        // Aggregate quantities in case an order contains
        // multiple lines for the same product.
        var orderedItems = items
            .GroupBy(x => x.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .OrderBy(x => x.ProductId)
            .ToList();

        var productIds = orderedItems
            .Select(x => x.ProductId)
            .ToArray();

        // Lock all existing products in a consistent order.
        var inventoryItems = await _context.InventoryItems
            .FromSqlInterpolated($"""
                SELECT *
                FROM "InventoryItems"
                WHERE "ProductId" = ANY({productIds})
                ORDER BY "ProductId"
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        var inventoryByProductId = inventoryItems
            .ToDictionary(x => x.ProductId);

        // First validate that every product exists.
        foreach (var item in orderedItems)
        {
            if (!inventoryByProductId.TryGetValue(
                    item.ProductId, out _))
            {
                return new InventoryProcessingResult
                {
                    Status = InventoryProcessingStatus.ProductNotFound,
                    ProductId = item.ProductId,
                    RequestedQuantity = null,
                    AvailableQuantity = null
                };
            }
        }

        // Then validate that every product has sufficient stock.
        foreach (var item in orderedItems)
        {
            var inventory = inventoryByProductId[item.ProductId];

            if (inventory.Quantity < item.Quantity)
            {
                return new InventoryProcessingResult
                {
                    Status = InventoryProcessingStatus.InsufficientInventory,
                    ProductId = item.ProductId,
                    RequestedQuantity = item.Quantity,
                    AvailableQuantity = inventory.Quantity
                };
            }
        }

        // All products exist and have sufficient stock.
        // Now we can safely update every inventory record.
        foreach (var item in orderedItems)
        {
            var inventory = inventoryByProductId[item.ProductId];

            inventory.Quantity -= item.Quantity;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new InventoryProcessingResult
        {
            Status = InventoryProcessingStatus.Reserved,
            ProductId = null,
            RequestedQuantity = null,
            AvailableQuantity = null
        };
    } 
}