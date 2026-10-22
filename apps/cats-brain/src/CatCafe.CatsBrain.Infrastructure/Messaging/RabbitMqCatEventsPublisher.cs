using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Infrastructure.Messaging;

/// <summary>
/// Адаптер публикации интеграционных событий в RabbitMQ Exchange (catcafe.events).
/// </summary>
public class RabbitMqCatEventsPublisher : ICatEventsPublisher
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqCatEventsPublisher> _logger;

    public RabbitMqCatEventsPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqCatEventsPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishMovementAsync(CatMovementUpdateIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.movement.update"
        throw new NotImplementedException("TODO: Реализовать отправку cat.movement.update");
    }

    public Task PublishActionStartedAsync(CatActionStartedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.action.started"
        throw new NotImplementedException("TODO: Реализовать отправку cat.action.started");
    }

    public Task PublishActionEndedAsync(CatActionEndedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.action.ended"
        throw new NotImplementedException("TODO: Реализовать отправку cat.action.ended");
    }

    public Task PublishVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Сериализовать @event в JSON и отправить с RoutingKey: "cat.vitals.effect" для Cat-Worker
        throw new NotImplementedException("TODO: Реализовать отправку cat.vitals.effect");
    }
}
