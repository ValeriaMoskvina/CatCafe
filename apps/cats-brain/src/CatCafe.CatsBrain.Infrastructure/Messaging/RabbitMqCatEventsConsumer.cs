using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Infrastructure.Messaging;

/// <summary>
/// Фоновый консьюмер сообщений из брокера RabbitMQ:
/// - cat.created (создание нового кота на сервере)
/// - user.interacted.feed (команда кормления от игрока)
/// - user.interacted.pet (команда поглаживания от игрока)
/// </summary>
public class RabbitMqCatEventsConsumer : BackgroundService
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqCatEventsConsumer> _logger;

    public RabbitMqCatEventsConsumer(
        ISimulationEngine simulationEngine,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqCatEventsConsumer> logger)
    {
        _simulationEngine = simulationEngine;
        _options = options.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO: Подключиться к RabbitMQ, подписаться на очереди и передавать события в _simulationEngine
        return Task.CompletedTask;
    }
}
