using Microsoft.Extensions.Hosting;

namespace CatCafe.CatsBrain.Infrastructure.Messaging;

public class RabbitMqCatEventsConsumer : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.CompletedTask;
    }
}
