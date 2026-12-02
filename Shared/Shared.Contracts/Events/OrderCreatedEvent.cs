namespace Shared.Contracts.Events;

public class OrderCreatedEvent
{
    public required Guid MessageId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public List<OrderItemEvent> Items { get; init; } = [];
}

public record OrderItemEvent
{
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}