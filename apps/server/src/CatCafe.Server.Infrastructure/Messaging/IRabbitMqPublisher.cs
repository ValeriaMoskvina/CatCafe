namespace CatCafe.Server.Infrastructure.Messaging;

public interface IRabbitMqPublisher
{
    Task PublishAsync(string eventType, string content, CancellationToken cancellationToken = default);
}

