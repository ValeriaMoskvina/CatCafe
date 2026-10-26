using CatCafe.CatsBrain.Application.Contracts;

namespace CatCafe.CatsBrain.Application.Ports;

public interface ISimulationEngine
{
    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleUserFeedAsync(UserFeedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleUserPetAsync(UserPetIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatDiedAsync(Guid catId, CancellationToken cancellationToken = default);
    Task TickAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
