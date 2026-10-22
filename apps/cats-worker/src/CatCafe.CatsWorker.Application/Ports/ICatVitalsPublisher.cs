using CatCafe.CatsWorker.Application.Contracts;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт отправки исходящих событий виталов в RabbitMQ Exchange.
/// </summary>
public interface ICatVitalsPublisher
{
    Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default);
}
