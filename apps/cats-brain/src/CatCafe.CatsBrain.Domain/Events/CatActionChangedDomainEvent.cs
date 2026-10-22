using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: действие кота изменилось (например, лег спать, закончил бой, его погладили).
/// </summary>
public sealed record CatActionChangedDomainEvent(
    Guid CatId,
    CatActionType PreviousAction,
    CatActionType NewAction,
    Guid? EngagedWithCatId,
    DateTimeOffset ChangedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => ChangedAt;
}
