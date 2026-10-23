using CatCafe.CatsWorker.Application.Contracts;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт координации расчёта физиологических показателей кошек.
/// </summary>
public interface IVitalsEngine
{
    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default);
}
