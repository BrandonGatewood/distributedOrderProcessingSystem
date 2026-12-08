using RabbitMQ.Client;
using Shared.Messaging.Constants;
using Shared.Messaging.Interfaces;

namespace OrderService.Infrastructure.Messaging;

public class OrderRabbitMqTopology(
    IRabbitMqConnection connection)
{
    private readonly IRabbitMqConnection _connection = connection;

    public async Task ConfigureAsync(
        CancellationToken cancellationToken)
    {
        await using var channel =
            await _connection.Connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        // Declare exchanges
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqConstants.OrderExchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqConstants.InventoryExchange,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        // Declare queues
        await channel.QueueDeclareAsync(
            queue: RabbitMqConstants.OrderInventoryReservedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: RabbitMqConstants.OrderInventoryFailedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Bind queues to exchanges
        await channel.QueueBindAsync(
            queue: RabbitMqConstants.OrderInventoryReservedQueue,
            exchange: RabbitMqConstants.InventoryExchange,
            routingKey: RabbitMqConstants.InventoryReservedRoutingKey,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: RabbitMqConstants.OrderInventoryFailedQueue,
            exchange: RabbitMqConstants.InventoryExchange,
            routingKey: RabbitMqConstants.InventoryFailedRoutingKey,
            cancellationToken: cancellationToken);
    }
}
