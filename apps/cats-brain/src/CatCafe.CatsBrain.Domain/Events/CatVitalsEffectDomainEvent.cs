namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: эффект поведения кота на его физиологические показатели.
/// Передается в микросервис Cat-Worker для изменения голода/счастья/здоровья.
/// </summary>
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
