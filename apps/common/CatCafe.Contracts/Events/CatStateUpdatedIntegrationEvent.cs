namespace CatCafe.Contracts.Events;

public sealed record CatStateUpdatedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    int Health,
    int Hunger,
    int Happiness,
    int Energy,
    DateTimeOffset? DeathTime,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
