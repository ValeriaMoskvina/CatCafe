using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatDiedDomainEvent(
    Guid CatId,
    DateTimeOffset DeathTime,
    DateTimeOffset OccurredOn
) : IDomainEvent;

