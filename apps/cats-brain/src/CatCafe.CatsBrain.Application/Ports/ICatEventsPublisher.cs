using CatCafe.CatsBrain.Application.Contracts;

namespace CatCafe.CatsBrain.Application.Ports;

/// <summary>
/// Порт для публикации исходящих событий Cat-Brain в брокер сообщений (RabbitMQ).
/// </summary>
public interface ICatEventsPublisher
{
    Task PublishMovementAsync(CatMovementUpdateIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishActionStartedAsync(CatActionStartedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishActionEndedAsync(CatActionEndedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
}
