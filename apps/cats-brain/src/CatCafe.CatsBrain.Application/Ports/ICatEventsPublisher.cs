using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.Contracts.Events;

namespace CatCafe.CatsBrain.Application.Ports;

public interface ICatEventsPublisher
{
    Task PublishMovementAsync(CatMovementUpdateIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishActionStartedAsync(CatActionStartedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishActionEndedAsync(CatActionEndedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishVitalsEffectAsync(CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishTrajectoryChangedAsync(CatTrajectoryChangedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task PublishVitalsEffectAsync(CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
}
