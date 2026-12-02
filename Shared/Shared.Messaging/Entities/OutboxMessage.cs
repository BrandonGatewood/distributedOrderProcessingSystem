namespace Shared.Messaging.Entities;

public class OutboxMessage
{
    public required Guid Id { get; set; }

    public required string Type { get; set; }

    public required string Payload { get; set; }

    public required DateTime CreatedAt { get; set; }

    public DateTime? PublishedAt { get; set; }
    
    public int AttemptCount { get; set; } = 0;

    public DateTime? NextAttemptAt { get; set; }

    public string? LastError { get; set; }

    public DateTime? DeadLetteredAt { get; set; }
}