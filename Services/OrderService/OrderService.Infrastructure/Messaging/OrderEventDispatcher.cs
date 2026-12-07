using System.Text.Json;
using Shared.Messaging.Interfaces;
using Shared.Messaging.Constants;
using Shared.Contracts.Events;

namespace OrderService.Infrastructure.Messaging;

public class OrderEventDispatcher(
    IEventPublisher eventPublisher)
    : IEventDispatcher
{
    private readonly IEventPublisher _eventPublisher = eventPublisher;

    public async Task DispatchAsync(
        string type,
        string payload,
        CancellationToken cancellationToken)
    {
        switch (type)
        {
            case nameof(OrderCreatedEvent):
            {
                var message =
                    JsonSerializer.Deserialize<OrderCreatedEvent>(payload)
                    ?? throw new InvalidOperationException(
                        "Failed to deserialize OrderCreatedEvent.");

                await _eventPublisher.PublishAsync(
                    RabbitMqConstants.OrderExchange,
                    RabbitMqConstants.OrderCreatedRoutingKey,
                    message,
                    cancellationToken);

                break;
            }

            default:
                throw new NotSupportedException(
                    $"Unsupported outbox event type: {type}");
        }
    }
}