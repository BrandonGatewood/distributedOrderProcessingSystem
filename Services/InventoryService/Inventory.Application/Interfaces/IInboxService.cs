using Shared.Contracts.Events;

namespace Inventory.Application.Interfaces;

public interface IInboxService
{
    Task SaveMessageAsync(
        Guid messageId,
        string payload,
        CancellationToken cancellationToken);
}