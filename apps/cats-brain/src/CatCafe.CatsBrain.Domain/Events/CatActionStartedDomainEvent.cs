using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Domain.Events;

public sealed record CatActionStartedDomainEvent(
    Guid CatId,
    CatActionType Action,
    Guid? TargetCatId,
    double DurationSeconds,
    DateTimeOffset StartedAt,
    Guid ActionId = default
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => StartedAt;
}
