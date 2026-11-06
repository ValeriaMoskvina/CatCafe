namespace CatCafe.CatsBrain.Domain.Events;

public sealed record CatVitalsEffectDomainEvent(
    Guid CatId,
    string Reason,
    double DeltaHealth,
    double DeltaHunger,
    double DeltaHappiness,
    DateTimeOffset Timestamp
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => Timestamp;
}
