namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = null!;
    public string Content { get; set; } = null!;
    public DateTimeOffset OccurredOnUtc { get; set; }
    public DateTimeOffset? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }

    // Distributed tracing context
    public string? TraceParent { get; set; }
    public string? TraceState { get; set; }
    public string? CorrelationId { get; set; }

    // State management
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
    public int Attempts { get; set; } = 0;
    public DateTimeOffset LastUpdatedUtc { get; set; } = DateTimeOffset.UtcNow;

    // Lease mechanism
    public string? LeasedBy { get; set; }
    public DateTimeOffset? LeaseExpiresAtUtc { get; set; }

    // Backward-compatibility helpers (not mapped to database columns)
    public int RetryCount
    {
        get => Attempts;
        set => Attempts = value;
    }

    public bool IsDeadLetter
    {
        get => Status == OutboxStatus.DeadLetter;
        set
        {
            if (value)
            {
                Status = OutboxStatus.DeadLetter;
            }
            else if (Status == OutboxStatus.DeadLetter)
            {
                Status = OutboxStatus.Pending;
            }
        }
    }
}
