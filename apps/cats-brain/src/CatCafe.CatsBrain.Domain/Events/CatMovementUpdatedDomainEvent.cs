using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Events;

public sealed record CatMovementUpdatedDomainEvent(
    Guid CatId,
    CatMovement Movement
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => Movement.StartedAt;
}
