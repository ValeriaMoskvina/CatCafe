using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: кот завершил дискретное действие.
/// </summary>
public sealed record CatActionEndedDomainEvent(
    Guid CatId,
    CatActionType Action,
    DateTimeOffset EndedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => EndedAt;
}
