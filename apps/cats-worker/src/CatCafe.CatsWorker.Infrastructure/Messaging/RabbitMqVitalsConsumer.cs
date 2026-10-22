using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

/// <summary>
/// Фоновый консьюмер сообщений из RabbitMQ:
/// - cat.created (создание нового кота на сервере)
/// - cat.vitals.effect (применение эффектов от действий кота в Cat-Brain)
/// </summary>
public class RabbitMqVitalsConsumer : BackgroundService
{
    private readonly IVitalsEngine _vitalsEngine;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqVitalsConsumer> _logger;

    public RabbitMqVitalsConsumer(
        IVitalsEngine vitalsEngine,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqVitalsConsumer> logger)
    {
        _vitalsEngine = vitalsEngine;
        _options = options.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO: Подключиться к RabbitMQ, подписаться на очереди и передавать события в _vitalsEngine
        return Task.CompletedTask;
    }
}
