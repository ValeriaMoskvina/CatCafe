using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatStateUpdatedDomainEvent(
    Guid CatId,
    CatStateSnapshot NewState,
    DateTimeOffset OccurredOn
) : IDomainEvent;

