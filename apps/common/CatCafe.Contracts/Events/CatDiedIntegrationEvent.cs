namespace CatCafe.Contracts.Events;

public sealed record CatDiedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    DateTimeOffset DeathTime,
    string DeathReason,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
