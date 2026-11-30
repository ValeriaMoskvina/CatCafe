using CatCafe.Contracts.Models;

namespace CatCafe.Contracts.Events;

public sealed record CatCreatedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    Guid OwnerId,
    string Name,
    string Breed,
    string CoatColor,
    string Gender,
    string Character,
    CatCoefficientsDto Coefficients,
    PositionDto InitialPosition,
    DateTimeOffset OccurredOn,
    int? Health = null,
    int? Hunger = null,
    int? Happiness = null,
    DateTimeOffset? DeathTime = null) : IIntegrationEvent;
