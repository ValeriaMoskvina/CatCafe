using CatCafe.Contracts.Events;

namespace CatCafe.CatsWorker.Application.Ports;

public interface ICatVitalsPublisher
{
    Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishStateUpdatedAsync(Contracts.CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishCatDiedAsync(Contracts.CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default);
}
