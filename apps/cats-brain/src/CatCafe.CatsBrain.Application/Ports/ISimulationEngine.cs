using CatCafe.CatsBrain.Application.Contracts;

namespace CatCafe.CatsBrain.Application.Ports;

/// <summary>
/// Порт координации пространственной симуляции кафе.
/// </summary>
public interface ISimulationEngine
{
    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleUserFeedAsync(UserFeedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleUserPetAsync(UserPetIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task TickAsync(DateTimeOffset now, CancellationToken cancellationToken = default);
}
