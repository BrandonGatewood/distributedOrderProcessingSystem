using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Shared.Messaging.Services;

public class InboxService(
    IServiceScopeFactory scopeFactory,
    ILogger<InboxService> logger)
    : IInboxService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<InboxService> _logger = logger;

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
        InboxMessage? message = null;

        try
        {
           await using var scope = _scopeFactory.CreateAsyncScope();

            var inboxRepository = scope.ServiceProvider
                .GetRequiredService<IInboxRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var eventHandler = scope.ServiceProvider
                .GetRequiredService<IEventHandler>();

            await using var transaction =
                await unitOfWork.BeginTransactionAsync(
                    cancellationToken);

            message = await inboxRepository.GetNextUnprocessedMessageAsync(
                DateTime.UtcNow,
                cancellationToken);

            if (message == null)
            {
                return false;
            }

            await eventHandler.HandleAsync(
                message.Type,
                message.Payload,
                cancellationToken);

            bool updated = await inboxRepository.MarkAsProcessedAsync(
                message.Id,
                cancellationToken);

            if (!updated)
            {
                throw new InvalidOperationException(
                    $"Inbox message {message.Id} could not be marked as processed.");
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Inbox message {MessageId} processed successfully.",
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
                    "An error occurred before an inbox message could be retrieved.");

                throw;
            }

            int attemptCount = message.AttemptCount + 1;

            _logger.LogError(
                ex,
                "Failed to process inbox message {MessageId}. Attempt {AttemptCount}/{MaxAttempts}.",
                message.Id,
                attemptCount,
                MaxAttempts);

            // The original transaction and DI scope have been disposed here.
            // Use a fresh scope to update the retry information.

            await using var retryScope =
                _scopeFactory.CreateAsyncScope();

            var retryRepository = retryScope.ServiceProvider
                .GetRequiredService<IInboxRepository>();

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
                        "Inbox message {MessageId} of type {MessageType} moved to dead-letter status after {AttemptCount} attempts.",
                        message.Id,
                        message.Type,
                        attemptCount);
                }
                else
                {
                    _logger.LogWarning(
                        "Dead-letter update skipped for inbox message {MessageId}. The message state or attempt count has changed.",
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
                        "Failed to process inbox message {MessageId} of type {MessageType}. Attempt {AttemptCount}/{MaxAttempts}. Next retry at {NextAttemptAt}.",
                        message.Id,
                        message.Type,
                        attemptCount,
                        MaxAttempts,
                        nextAttemptAt);
                }
                else
                {
                    _logger.LogWarning(
                        "Retry scheduling skipped for inbox message {MessageId}. The message state or attempt count has changed.",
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