namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = null!;
    public string Content { get; set; } = null!;
    public DateTimeOffset OccurredOnUtc { get; set; }
    public DateTimeOffset? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; } = 0;
    public bool IsDeadLetter { get; set; } = false;
    public string? TraceParent { get; set; }
    public string? TraceState { get; set; }
    public string? CorrelationId { get; set; }
}
