using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatActionStartedDomainEvent(
    Guid CatId,
    CatActionType Action,
    Guid? TargetCatId,
    DateTimeOffset OccurredOn
) : IDomainEvent;

