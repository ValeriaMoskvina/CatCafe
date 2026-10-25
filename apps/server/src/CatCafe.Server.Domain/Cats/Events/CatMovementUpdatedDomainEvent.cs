using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatMovementUpdatedDomainEvent(
    Guid CatId,
    CatMovement Movement,
    DateTimeOffset OccurredOn
) : IDomainEvent;
