using Inventory.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;
using Shared.Messaging.Entities;
using Shared.Messaging.Interfaces;

namespace Inventory.Application.Services;

public class InventoryInboxService(
     ILogger<InventoryInboxService> logger,
    IInboxRepository inboxRepository)
    : IInventoryInboxService
{
    private readonly ILogger<InventoryInboxService> _logger = logger;
    private readonly IInboxRepository _inboxRepository = inboxRepository; 

    public async Task SaveMessageAsync(
        Guid messageId,
        string payload,
        CancellationToken cancellationToken)
    {
         var inboxMessage = new InboxMessage
        {
            Id = messageId,
            Type = nameof(OrderCreatedEvent),
            Payload = payload,
            ReceivedAt = DateTime.UtcNow
        };

        bool inserted = await _inboxRepository.TryAddAsync(
            inboxMessage,
            cancellationToken);

        if (inserted)
        {
            _logger.LogInformation(
                "Saved {MessageType} with MessageId {MessageId} to inbox",
                inboxMessage.Type,
                inboxMessage.Id);
        }
        else
        {
            _logger.LogInformation(
                "Duplicate {MessageType} with MessageId {MessageId} detected. Ignoring.",
                inboxMessage.Type,
                inboxMessage.Id);
        }
    }
}