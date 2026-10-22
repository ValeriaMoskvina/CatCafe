namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Исходящее событие для микросервиса Cat-Worker:
/// эффект действий кота (еда, поглаживание, драка, ласка) на физиологические статы.
/// </summary>
public sealed record CatVitalsEffectIntegrationEvent(
    Guid CatId,
    string Reason,
    double DeltaHealth,
    double DeltaHunger,
    double DeltaHappiness,
    DateTimeOffset Timestamp
);
