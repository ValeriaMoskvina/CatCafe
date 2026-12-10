using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Cats.Events;

public sealed record CatCreatedDomainEvent(
    Guid CatId,
    Guid OwnerId,
    string Name,
    Gender Gender,
    CatBreed Breed,
    CoatColor Color,
    CatCharacter Character,
    CatCoefficients Coefficients,
    Position InitialPosition,
    DateTimeOffset OccurredOn
) : IIntegrationOutboxEvent;
