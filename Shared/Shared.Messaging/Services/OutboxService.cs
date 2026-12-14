using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Shared.Messaging.Services;

public class OutboxService(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxService> logger)
    : IOutboxService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<OutboxService> _logger = logger;

    private const int BatchSize = 20;
    private const int MaxAttempts = 5;
    private const int BaseDelaySeconds = 5;
    private const int MaxDelaySeconds = 300;

    public async Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken)
    {
        for (int i = 0; i < BatchSize; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool processed = await ProcessNextMessageAsync(
                cancellationToken);

            if (!processed)
                break; 
        } 
    }


    private async Task<bool> ProcessNextMessageAsync(
        CancellationToken cancellationToken)
    {
        OutboxMessage? message = null;

        try
        {
           await using var scope = _scopeFactory.CreateAsyncScope();

            var outboxRepository = scope.ServiceProvider
                .GetRequiredService<IOutboxRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var eventDispatcher = scope.ServiceProvider
                .GetRequiredService<IEventDispatcher>();

            await using var transaction =
                await unitOfWork.BeginTransactionAsync(
                    cancellationToken);

            message = await outboxRepository.GetNextUnpublishedMessageAsync(
                DateTime.UtcNow,
                cancellationToken);

            if (message == null)
            {
                return false;
            }

            await eventDispatcher.DispatchAsync(
                message.Type,
                message.Payload,
                cancellationToken);

            bool updated = await outboxRepository.MarkAsPublishedAsync(
                message.Id,
                cancellationToken);

            if (!updated)
            {
                throw new InvalidOperationException(
                    $"Outbox message {message.Id} could not be marked as published.");
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Outbox message {MessageId} published successfully.",
                message.Id);

            return true; 
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (message == null)
            {
                _logger.LogError(
                    ex,
                    "An error occurred before an outbox message could be retrieved.");

                throw;
            }

            int attemptCount = message.AttemptCount + 1;

            _logger.LogError(
                ex,
                "Failed to publish outbox message {MessageId}. Attempt {AttemptCount}/{MaxAttempts}.",
                message.Id,
                attemptCount,
                MaxAttempts);

            // The original transaction and DI scope have been disposed here.
            // Use a fresh scope to update the retry information.

            await using var retryScope =
                _scopeFactory.CreateAsyncScope();

            var retryRepository = retryScope.ServiceProvider
                .GetRequiredService<IOutboxRepository>();

            if (attemptCount >= MaxAttempts)
            {
                bool updated = await retryRepository.MarkAsDeadLetterAsync(
                    message.Id,
                    attemptCount,
                    DateTime.UtcNow,
                    GetErrorDetails(ex),
                    cancellationToken);

                if (updated)
                {
                    _logger.LogError(
                        ex,
                        "Outbox message {MessageId} of type {MessageType} moved to dead-letter status after {AttemptCount} attempts.",
                        message.Id,
                        message.Type,
                        attemptCount);
                }
                else
                {
                    _logger.LogWarning(
                        "Dead-letter update skipped for outbox message {MessageId}. The message state or attempt count has changed.",
                        message.Id);
                }
            }
            else
            {
                var delay = CalculateRetryDelay(attemptCount);
                var nextAttemptAt = DateTime.UtcNow.Add(delay);

                bool updated = await retryRepository.ScheduleRetryAsync(
                    message.Id,
                    attemptCount,
                    nextAttemptAt,
                    GetErrorDetails(ex),
                    cancellationToken);

                if (updated)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to publish outbox message {MessageId} of type {MessageType}. Attempt {AttemptCount}/{MaxAttempts}. Next retry at {NextAttemptAt}.",
                        message.Id,
                        message.Type,
                        attemptCount,
                        MaxAttempts,
                        nextAttemptAt);
                }
                else
                {
                    _logger.LogWarning(
                        "Retry scheduling skipped for outbox message {MessageId}. The message state or attempt count has changed.",
                        message.Id);
                }
            }

            // A failed message does not stop the remaining batch.
            return true;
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