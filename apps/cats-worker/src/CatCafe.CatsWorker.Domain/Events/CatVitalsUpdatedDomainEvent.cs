namespace CatCafe.CatsWorker.Domain.Events;

/// <summary>
/// Доменное событие: показатели здоровья, голода или счастья кота изменились.
/// </summary>
public sealed record CatVitalsUpdatedDomainEvent(
    Guid CatId,
    double Health,
    double Hunger,
    double Happiness,
    DateTimeOffset UpdatedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => UpdatedAt;
}
