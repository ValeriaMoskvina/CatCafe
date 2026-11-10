namespace CatCafe.CatsBrain.Domain.Events;

public sealed record CatVitalsEffectDomainEvent(
    Guid CatId,
    string Reason,
    double DeltaHealth,
    double DeltaHunger,
    double DeltaHappiness,
    DateTimeOffset Timestamp,
    Guid ActionId = default
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => Timestamp;
}
