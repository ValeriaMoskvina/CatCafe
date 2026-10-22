using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Входящее интеграционное событие от Server: создан новый кот.
/// </summary>
public sealed record CatCreatedIntegrationEvent(
    Guid CatId,
    Guid OwnerId,
    string Name,
    string Breed,
    string CoatColor,
    string Gender,
    CatCharacter Character,
    CatCoefficients Coefficients,
    Position InitialPosition,
    DateTimeOffset CreatedAt
);
