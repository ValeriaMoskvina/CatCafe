using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Domain.Events;

public sealed record CatActionEndedDomainEvent(
    Guid CatId,
    CatActionType Action,
    DateTimeOffset EndedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => EndedAt;
}
