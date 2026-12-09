using RabbitMQ.Client;
using Shared.Messaging.Constants;
using Shared.Messaging.Interfaces;

namespace Inventory.Infrastructure.Messaging;

public class InventoryServiceTopology(
    IRabbitMqConnection connection)
{
    private readonly IRabbitMqConnection _connection = connection;

    public async Task ConfigureAsync(
        CancellationToken cancellationToken)
    {
        await using var channel =
            await _connection.Connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        // Declare exchange
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqConstants.OrderExchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        // Declare queue
        await channel.QueueDeclareAsync(
            queue: RabbitMqConstants.InventoryOrderCreatedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Bind queue to exchange
        await channel.QueueBindAsync(
            queue: RabbitMqConstants.InventoryOrderCreatedQueue,
            exchange: RabbitMqConstants.OrderExchange,
            routingKey: RabbitMqConstants.OrderCreatedRoutingKey,
            cancellationToken: cancellationToken);
    }
}
