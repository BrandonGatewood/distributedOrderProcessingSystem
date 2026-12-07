using Microsoft.Extensions.Logging;
using Shared.Messaging.Interfaces;

namespace Shared.Messaging.Services;

public class OutboxService(
    IOutboxRepository outboxRepository,
    IEventDispatcher eventDispatcher,
    ILogger<OutboxService> logger)
    : IOutboxService
{
    private readonly IOutboxRepository _outboxRepository = outboxRepository;

    private readonly IEventDispatcher _eventDispatcher = eventDispatcher;

    private readonly ILogger<OutboxService> _logger = logger;

    private const int BatchSize = 20;
    private const int MaxAttempts = 5;
    private const int BaseDelaySeconds = 5;
    private const int MaxDelaySeconds = 300;

    public async Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var messages =
            await _outboxRepository.GetUnpublishedMessagesAsync(
                BatchSize,
                DateTime.UtcNow,
                cancellationToken);

        foreach (var message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await _eventDispatcher.DispatchAsync(
                    message.Type,
                    message.Payload,
                    cancellationToken);

                await _outboxRepository.MarkAsPublishedAsync(
                    message.Id,
                    cancellationToken);

                _logger.LogInformation(
                    "Outbox message {MessageId} published successfully.",
                    message.Id);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                int attemptCount = message.AttemptCount + 1;

                _logger.LogError(
                    ex,
                    "Failed to publish outbox message {MessageId}. Attempt {AttemptCount}/{MaxAttempts}.",
                    message.Id,
                    attemptCount,
                    MaxAttempts);

                if (attemptCount >= MaxAttempts)
                {
                    await _outboxRepository.MarkAsDeadLetterAsync(
                        message.Id,
                        attemptCount,
                        DateTime.UtcNow,
                        GetErrorDetails(ex),
                        cancellationToken);

                    _logger.LogError(
                        "Outbox message {MessageId} moved to dead-letter status after {AttemptCount} attempts.",
                        message.Id,
                        attemptCount); 
                }
                else
                {
                    var delay = CalculateRetryDelay(attemptCount);

                    var nextAttemptAt = DateTime.UtcNow.Add(delay);

                    await _outboxRepository.ScheduleRetryAsync(
                        message.Id,
                        attemptCount,
                        nextAttemptAt,
                        GetErrorDetails(ex),
                        cancellationToken);

                    _logger.LogWarning(
                        "Outbox message {MessageId} scheduled for retry at {NextAttemptAt}.",
                        message.Id,
                        nextAttemptAt);
                }
            }
        }
    }

    private static TimeSpan CalculateRetryDelay(int attemptCount)
    {
        double delaySeconds = Math.Min(
            BaseDelaySeconds * Math.Pow(2, attemptCount - 1),
            MaxDelaySeconds);

        return TimeSpan.FromSeconds(delaySeconds);
    }

    private static string GetErrorDetails(Exception exception)
    {
        const int MaxLength = 2000;

        var error = exception.ToString();

        return error.Length <= MaxLength
            ? error
            : error[..MaxLength];
    }
}