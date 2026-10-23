using CatCafe.CatsWorker.Domain.Enums;

namespace CatCafe.CatsWorker.Domain.Events;

/// <summary>
/// Доменное событие: кот умер (от голода, тоски или травм).
/// </summary>
public sealed record CatDiedDomainEvent(
    Guid CatId,
    DeathReason Reason,
    DateTimeOffset DiedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => DiedAt;
}
