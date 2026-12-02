namespace Shared.Messaging.Entities;

public class OutboxMessage
{
    public required Guid Id { get; set; }

    public required string Type { get; set; } = string.Empty;

    public required string Payload { get; set; } = string.Empty;

    public required DateTime CreatedAt { get; set; }

    public required DateTime? PublishedAt { get; set; }
    
    public required int AttemptCount { get; set; }

    public required DateTime? NextAttemptAt { get; set; }

    public required string? LastError { get; set; }

    public required DateTime? DeadLetteredAt { get; set; }
}