using CatCafe.CatsWorker.Application.Contracts;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт координации расчёта физиологических показателей кошек.
/// </summary>
public interface IVitalsEngine
{
    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatCreatedAsync(Contracts.CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleVitalsEffectAsync(Contracts.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatFedAsync(CatFedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatPettedAsync(CatPettedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default);
}
