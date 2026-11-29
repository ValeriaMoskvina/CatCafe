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
    double? Health = null,
    double? Hunger = null,
    double? Happiness = null,
    DateTimeOffset? DeathTime = null) : IIntegrationEvent;
