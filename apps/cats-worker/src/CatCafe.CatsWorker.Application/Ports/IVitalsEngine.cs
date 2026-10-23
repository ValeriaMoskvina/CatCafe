using System.Diagnostics.CodeAnalysis;
using CatCafe.CatsWorker.Application.Contracts;
using CatCafe.CatsWorker.Domain.Entities;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт координации расчёта физиологических показателей кошек.
/// </summary>
public interface IVitalsEngine
{
    int TrackedCatsCount { get; }
    IReadOnlyCollection<CatVitals> TrackedCats { get; }

    bool TryGetCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals);
    bool TryAddCat(CatVitals vitals);
    bool TryRemoveCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals);

    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default);
}
