namespace Inventory.Application.Interfaces;

public interface IInventoryInboxService
{
    Task SaveMessageAsync(
        Guid messageId,
        string payload,
        CancellationToken cancellationToken);
}