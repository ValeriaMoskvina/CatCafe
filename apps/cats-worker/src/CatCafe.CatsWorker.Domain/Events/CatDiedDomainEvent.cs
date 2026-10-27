using CatCafe.CatsWorker.Domain.Enums;

namespace CatCafe.CatsWorker.Domain.Events;

public sealed record CatDiedDomainEvent(
    Guid CatId,
    DeathReason Reason,
    DateTimeOffset DiedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => DiedAt;
}
