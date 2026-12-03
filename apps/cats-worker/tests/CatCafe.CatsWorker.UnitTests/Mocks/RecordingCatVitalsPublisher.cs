using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;

namespace CatCafe.CatsWorker.UnitTests.Mocks;

public class RecordingCatVitalsPublisher : ICatVitalsPublisher
{
    public List<CatStateUpdatedIntegrationEvent> StateUpdates { get; } = [];
    public List<CatDiedIntegrationEvent> Deaths { get; } = [];

    public Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        StateUpdates.Add(@event);
        return Task.CompletedTask;
    }

    public Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        Deaths.Add(@event);
        return Task.CompletedTask;
    }
}
