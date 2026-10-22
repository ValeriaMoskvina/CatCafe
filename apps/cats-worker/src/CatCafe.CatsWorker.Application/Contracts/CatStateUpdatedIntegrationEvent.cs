namespace CatCafe.CatsWorker.Application.Contracts;

/// <summary>
/// Исходящее событие для Server (и SignalR клиентам): обновленные показатели здоровья, голода и счастья кота.
/// </summary>
public sealed record CatStateUpdatedIntegrationEvent(
    Guid CatId,
    double Health,
    double Hunger,
    double Happiness,
    DateTimeOffset UpdatedAt
);
