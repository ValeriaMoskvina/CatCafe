using CatCafe.Contracts.Events;

namespace CatCafe.CatsWorker.Application.Ports;

public interface ICatVitalsPublisher
{
    Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default);
}
