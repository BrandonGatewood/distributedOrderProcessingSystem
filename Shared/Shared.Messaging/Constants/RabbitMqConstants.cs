namespace Shared.Messaging.Constants;

public static class RabbitMqConstants
{
   // Exchanges
    public const string OrderExchange = "order_exchange";
    public const string InventoryExchange = "inventory_exchange";

    // Routing keys
    public const string OrderCreatedRoutingKey = "order.created";
    public const string InventoryReservedRoutingKey = "inventory.reserved";
    public const string InventoryFailedRoutingKey = "inventory.failed";

    // Queues
    public const string InventoryOrderCreatedQueue = "inventory.order-created";
    public const string OrderInventoryReservedQueue = "order.inventory-reserved";
    public const string OrderInventoryFailedQueue = "order.inventory-failed"; 
} 