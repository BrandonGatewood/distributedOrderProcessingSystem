using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Messaging.Interfaces;
using Microsoft.Extensions.Logging;

namespace Shared.Messaging.RabbitMq;

/*
    implement Inbox pattern to avoid processing the same message multiple times. 
    Add BasicQosAsync to limit the number of unacknowledged messages per consumer.
*/

public class EventConsumer(
    ILogger<EventConsumer> logger,
    IRabbitMqConnection connection)
    : IEventConsumer
{
    private readonly ILogger<EventConsumer> _logger = logger;
    private readonly IRabbitMqConnection _connection = connection;

    public async Task ConsumeAsync<T>(
        string queue,
        Func<T, Task> callback,
        CancellationToken cancellationToken)
    {
        // Create channel
        await using var channel =
            await _connection.Connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        // Message received
        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                var body = args.Body.ToArray();

                var json = Encoding.UTF8.GetString(body);

                var receivedMessage = JsonSerializer.Deserialize<T>(json);

                if (receivedMessage == null)
                {
                    _logger.LogWarning(
                        "Received invalid message from queue {Queue}",
                        queue);

                    await channel.BasicNackAsync(
                        args.DeliveryTag,
                        multiple: false,
                        requeue: false);

                    return;
                }

                await callback(receivedMessage);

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
