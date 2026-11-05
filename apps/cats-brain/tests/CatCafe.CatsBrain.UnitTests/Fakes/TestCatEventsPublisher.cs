using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;

namespace CatCafe.CatsBrain.UnitTests.Fakes;

public class TestCatEventsPublisher : ICatEventsPublisher
{
    public List<CatMovementUpdateIntegrationEvent> PublishedMovements { get; } = [];
    public List<CatActionStartedIntegrationEvent> PublishedActionsStarted { get; } = [];
    public List<CatActionEndedIntegrationEvent> PublishedActionsEnded { get; } = [];
    public List<CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent> PublishedVitalsEffects { get; } = [];

    public Task PublishMovementAsync(CatMovementUpdateIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        PublishedMovements.Add(@event);
        return Task.CompletedTask;
    }

    public Task PublishActionStartedAsync(CatActionStartedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        PublishedActionsStarted.Add(@event);
        return Task.CompletedTask;
    }

    public Task PublishActionEndedAsync(CatActionEndedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        PublishedActionsEnded.Add(@event);
        return Task.CompletedTask;
    }

    public Task PublishVitalsEffectAsync(CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        PublishedVitalsEffects.Add(@event);
        return Task.CompletedTask;
    }

    public Task PublishTrajectoryChangedAsync(CatTrajectoryChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task PublishActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task PublishVitalsEffectAsync(CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
