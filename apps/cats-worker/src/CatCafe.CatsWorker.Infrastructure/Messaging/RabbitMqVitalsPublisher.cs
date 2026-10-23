using CatCafe.CatsWorker.Application.Contracts;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

/// <summary>
/// Адаптер публикации событий обновления виталов и смерти кошек в RabbitMQ.
/// </summary>
public class RabbitMqVitalsPublisher : ICatVitalsPublisher
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqVitalsPublisher> _logger;

    public RabbitMqVitalsPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqVitalsPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.state.updated"
        throw new NotImplementedException("TODO: Реализовать отправку cat.state.updated");
    }

    public Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.died"
        throw new NotImplementedException("TODO: Реализовать отправку cat.died");
    }
}
