namespace CatCafe.CatsWorker.Domain.Events;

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
