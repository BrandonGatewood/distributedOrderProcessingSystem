using System.Text;
using System.Text.Json;
using Shared.Messaging.Interfaces;
using RabbitMQ.Client;
using Microsoft.Extensions.Logging;

namespace Shared.Messaging.RabbitMq;

public class EventPublisher(
    ILogger<EventPublisher> logger,
    IRabbitMqConnection connection)
    : IEventPublisher
{
    private readonly ILogger<EventPublisher> _logger = logger;
    private readonly IRabbitMqConnection _connection = connection;

    public async Task PublishAsync<T>(
        string exchange,
        string routingKey,
        T message,
        CancellationToken cancellationToken)
    {
        try
        {
            // Create channel
            await using var channel =
                await _connection.Connection.CreateChannelAsync(
                    new CreateChannelOptions(
                        publisherConfirmationsEnabled: true,
                        publisherConfirmationTrackingEnabled: true),
                    cancellationToken);

            var json = JsonSerializer.Serialize(message);

            var body = Encoding.UTF8.GetBytes(json);

            // Publish the message
            await channel.BasicPublishAsync(
                exchange: exchange,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: new BasicProperties
                {
                    DeliveryMode = DeliveryModes.Persistent
                },
                body: body,
                cancellationToken: cancellationToken
            );
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish event to exchange {Exchange} with routing key {RoutingKey}",
                exchange,
                routingKey
            );

            throw;
        }
    }
}