namespace CatCafe.CatsWorker.Application.Contracts;

/// <summary>
/// Входящее событие от Cat-Brain: применение эффектов действий кота (еда, поглаживание, драка, ласка).
/// </summary>
public sealed record CatVitalsEffectIntegrationEvent(
    Guid CatId,
    string Reason,
    double DeltaHealth,
    double DeltaHunger,
    double DeltaHappiness,
    DateTimeOffset Timestamp
);
