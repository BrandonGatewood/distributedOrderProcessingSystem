namespace Shared.Messaging.Entities;

public class InboxMessage
{
    public required Guid Id { get; set; }

    public required string Type { get; set; }

    public required string Payload { get; set; }

    public required DateTime ReceivedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }
    
    public int AttemptCount { get; set; } = 0;

    public DateTime? NextAttemptAt { get; set; }

    public string? LastError { get; set; }

    public DateTime? DeadLetteredAt { get; set; }
}