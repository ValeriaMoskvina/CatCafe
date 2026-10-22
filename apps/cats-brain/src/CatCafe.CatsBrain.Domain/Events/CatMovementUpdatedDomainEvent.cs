using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: вектор движения кота обновился (старт ходьбы, остановка, срыв пути).
/// </summary>
public sealed record CatMovementUpdatedDomainEvent(
    Guid CatId,
    CatActionType Action,
    CatMovement Movement
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => Movement.StartedAt;
}
