namespace CatCafe.Contracts.Events;

public sealed record CatFedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    Guid UserId,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
