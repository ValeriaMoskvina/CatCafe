using CatCafe.Contracts.Events;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт публикации событий жизненного цикла кошек в брокер сообщений.
/// </summary>
public interface ICatVitalsPublisher
{
    Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default);
}
