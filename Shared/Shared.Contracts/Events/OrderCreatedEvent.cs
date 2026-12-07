namespace Shared.Contracts.Events;

public class OrderCreatedEvent
{
    public required Guid MessageId { get; init; }
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required List<OrderItemEvent> Items { get; init; } = [];
}

public record OrderItemEvent
{
    public required Guid ProductId { get; init; }
    public required int Quantity { get; init; }
}