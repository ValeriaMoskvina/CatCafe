namespace CatCafe.Server.Infrastructure.Messaging;

public interface IRabbitMqPublisher
{
    Task PublishAsync(
        string eventType,
        string content,
        string? traceParent = null,
        string? traceState = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
