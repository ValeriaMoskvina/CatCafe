using System.Diagnostics.CodeAnalysis;
using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.Contracts.Events;

namespace CatCafe.CatsWorker.Application.Ports;

/// <summary>
/// Порт координации расчёта физиологических показателей кошек.
/// </summary>
public interface IVitalsEngine
{
    int TrackedCatsCount { get; }
    IReadOnlyCollection<CatVitals> TrackedCats { get; }
    IReadOnlyCollection<CatVitals> Cats { get; }

    bool TryAddCat(CatVitals vitals);
    bool TryGetCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals);
    bool TryRemoveCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals);
    int PruneDeadCats(TimeSpan gracePeriod, DateTimeOffset now);

    Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatFedAsync(CatFedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task HandleCatPettedAsync(CatPettedIntegrationEvent @event, CancellationToken cancellationToken = default);
    Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default);
}
