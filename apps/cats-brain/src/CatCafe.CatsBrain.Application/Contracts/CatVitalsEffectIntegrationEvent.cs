namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record CatVitalsEffectIntegrationEvent(
    Guid CatId,
    string Reason,
    double DeltaHealth,
    double DeltaHunger,
    double DeltaHappiness,
    DateTimeOffset Timestamp,
    Guid ActionId = default
);
