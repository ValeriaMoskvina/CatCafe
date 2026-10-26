namespace CatCafe.Contracts.Events;

public sealed record CatActionChangedIntegrationEvent(
    Guid EventId,
    Guid ActionId,
    string EncounterId,
    Guid ActorCatId,
    Guid TargetCatId,
    string Action,
    long MovementVersion,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
