using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: кот начал движение к целевой точке.
/// Передаётся во внешние сервисы как намерение движения (траектория для lerp).
/// </summary>
public sealed record CatMovementStartedDomainEvent(
    Guid CatId,
    Position FromPosition,
    Position TargetPosition,
    double Speed,
    CatActionType ActionType,
    DateTimeOffset StartedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => StartedAt;
}
