using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Shared.Messaging.Services;

public class InboxService(
    IInboxRepository inboxRepository,
    IServiceScopeFactory scopeFactory,
    ILogger<InboxService> logger)
    : IInboxService
{
    private readonly IInboxRepository _inboxRepository = inboxRepository;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<InboxService> _logger = logger;

    private const int BatchSize = 20;
    private const int MaxAttempts = 5;
    private const int BaseDelaySeconds = 5;
    private const int MaxDelaySeconds = 300;

    public async Task ProcessPendingMessagesAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var messages =
            await _inboxRepository.GetUnprocessedMessagesAsync(
                BatchSize,
                DateTime.UtcNow,
                cancellationToken);

        foreach (var message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var inboxRepository = scope.ServiceProvider
                .GetRequiredService<IInboxRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var eventHandler = scope.ServiceProvider
                .GetRequiredService<IEventHandler>();

            await ProcessMessageAsync(
                message,
                inboxRepository,
                unitOfWork,
                eventHandler,
                cancellationToken);
        }
    }

    private async Task ProcessMessageAsync(
        InboxMessage message,
        IInboxRepository inboxRepository,
        IUnitOfWork unitOfWork,
        IEventHandler eventHandler,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction =
                await unitOfWork.BeginTransactionAsync(
                    cancellationToken);

            await eventHandler.HandleAsync(
                message.Type,
                message.Payload,
                cancellationToken);

            /*
                Future enhancement: Outbox pattern for publishing inventory processing results from HandleAsync.
                    This should be done here or in the handleAsync method?
                    This just needs to save the message to OutboxMessage table for InventoryProcessingResult event.
            */

            await inboxRepository.MarkAsProcessedAsync(
                message.Id,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Inbox message {MessageId} processed successfully.",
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
                "Failed to process inbox message {MessageId}. Attempt {AttemptCount}/{MaxAttempts}.",
                message.Id,
                attemptCount,
                MaxAttempts);

            if (attemptCount >= MaxAttempts)
            {
                await inboxRepository.MarkAsDeadLetterAsync(
                    message.Id,
                    attemptCount,
                    DateTime.UtcNow,
                    GetErrorDetails(ex),
                    cancellationToken);
            }
            else
            {
                var delay = CalculateRetryDelay(attemptCount);
                var nextAttemptAt = DateTime.UtcNow.Add(delay);

                await inboxRepository.ScheduleRetryAsync(
                    message.Id,
                    attemptCount,
                    nextAttemptAt,
                    GetErrorDetails(ex),
                    cancellationToken);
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