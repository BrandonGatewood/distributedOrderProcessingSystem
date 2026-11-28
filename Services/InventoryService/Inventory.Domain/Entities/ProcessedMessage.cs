namespace Inventory.Domain.Entities;
public class ProcessedMessage
{
    public required Guid MessageId { get; set; }
    public required string MessageType { get; set; }

    public required DateTime ProcessedAt { get; set; }
}