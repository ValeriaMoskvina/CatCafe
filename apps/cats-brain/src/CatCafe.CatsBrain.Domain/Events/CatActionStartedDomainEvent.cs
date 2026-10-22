using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: кот начал дискретное действие (Eat, Pet, Lick, Fight, Stand).
/// </summary>
public sealed record CatActionStartedDomainEvent(
    Guid CatId,
    CatActionType Action,
    Guid? TargetCatId,
    double DurationSeconds,
    DateTimeOffset StartedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => StartedAt;
}
