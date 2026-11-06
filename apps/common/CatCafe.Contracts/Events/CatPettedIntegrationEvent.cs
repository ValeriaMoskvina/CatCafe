namespace CatCafe.Contracts.Events;

public sealed record CatPettedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    Guid UserId,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
