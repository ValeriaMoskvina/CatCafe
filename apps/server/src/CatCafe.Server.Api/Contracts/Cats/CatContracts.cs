using CatCafe.Server.Domain.Cats.Enums;

namespace CatCafe.Server.Api.Contracts.Cats;

public sealed record CreateCatRequest(
    string Name,
    Gender Gender,
    CatBreed Breed,
    CoatColor Color,
    CharacterType Character
);

public sealed record PositionDto(float X, float Y);

public sealed record CatMovementDto(
    long MovementVersion,
    CatActionType Action,
    PositionDto StartPosition,
    PositionDto TargetPosition,
    float Speed,
    DateTimeOffset StartedAt
);

public sealed record CatCoefficientsDto(
    float Tactility,
    float Happiness,
    float Satiety
);

public sealed record CatStateDto(
    int Health,
    int Hunger,
    int Happiness,
    DateTimeOffset DeathTime
);

public sealed record CatCharacterDto(
    CharacterType Type,
    string Name
);

public sealed record CatResponse(
    Guid Id,
    Guid OwnerId,
    string Name,
    Gender Gender,
    CatBreed Breed,
    CoatColor Color,
    CatCharacterDto Character,
    CatCoefficientsDto Coefficients,
    CatStateDto State,
    CatMovementDto Movement,
    bool IsAlive
);

public sealed record CatInteractionResponse(
    string Message,
    Guid CatId,
    DateTimeOffset Timestamp
);
