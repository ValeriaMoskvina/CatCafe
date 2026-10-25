namespace CatCafe.Server.Infrastructure.Messaging;

public class RabbitMqPublisher : IRabbitMqPublisher
{
    public Task PublishAsync(string eventType, string content, CancellationToken cancellationToken = default)
    {
        // Production implementation connects to RabbitMQ topic exchange
        return Task.CompletedTask;
    }
}

