namespace CatCafe.Server.Infrastructure.Persistence.Audit;

public sealed class CatCafeEventLog
{
    public Guid Id { get; set; }
    public Guid? AggregateId { get; set; }
    public string EventType { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public string? TraceId { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset OccurredOnUtc { get; set; }
}
