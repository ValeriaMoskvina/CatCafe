using CatCafe.CatsWorker.Application.Contracts;
using CatCafe.CatsWorker.Application.Ports;

namespace CatCafe.CatsWorker.UnitTests.Mocks;

public class DummyCatVitalsPublisher : ICatVitalsPublisher
{
    public Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
