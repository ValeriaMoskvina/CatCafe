namespace CatCafe.Contracts.Events;

public sealed record CatVitalsEffectIntegrationEvent(
    Guid EventId,
    Guid CatId,
    Guid ActionId,
    string Reason,
    int DeltaHealth,
    int DeltaHunger,
    int DeltaHappiness,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
