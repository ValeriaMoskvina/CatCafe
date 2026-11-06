namespace CatCafe.Server.Infrastructure.Messaging;

public class RabbitMqPublisher : IRabbitMqPublisher
{
    public Task PublishAsync(string eventType, string content, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

