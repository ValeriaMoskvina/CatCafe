using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatFedDomainEvent(
    Guid CatId,
    Guid UserId,
    DateTimeOffset OccurredOn
) : IIntegrationOutboxEvent;

