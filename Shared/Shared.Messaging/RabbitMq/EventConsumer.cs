
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Messaging.Interfaces;
using Microsoft.Extensions.Logging;

namespace Shared.Messaging.RabbitMq;

public class EventConsumer(
    ILogger<EventConsumer> logger,
    IRabbitMqConnection connection)
    : IEventConsumer
{
    private readonly ILogger<EventConsumer> _logger = logger;
    private readonly IRabbitMqConnection _connection = connection;

    public async Task ConsumeAsync(
        string queue,
        Func<string, Task> callback,
        CancellationToken cancellationToken)
    {
        // Create channel
        await using var channel =
            await _connection.Connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        // Limit unacknowledged messages
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        // Message received
        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                var payload = Encoding.UTF8.GetString(
                    args.Body.ToArray());

                await callback(payload);

                await channel.BasicAckAsync(
                    args.DeliveryTag,
                    multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing message from queue {Queue}",
                    queue);

                await channel.BasicNackAsync(
                    args.DeliveryTag,
                    multiple: false,
                    requeue: true);
            }
        };

        // Start listening
        await channel.BasicConsumeAsync(
            queue: queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        // Keep the BackgroundService alive
        await Task.Delay(
            Timeout.Infinite,
            cancellationToken);
    }
}
