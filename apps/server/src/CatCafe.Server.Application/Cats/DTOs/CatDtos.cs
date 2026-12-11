using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;

namespace CatCafe.Server.Application.Cats.DTOs;

public sealed record CreateCatRequest(
    string Name,
    Gender Gender,
    CatBreed Breed,
    CoatColor CoatColor,
    CharacterType Character
);

public sealed record UpdateCatMovementRequest(
    long MovementVersion,
    CatActionType Action,
    Position StartPosition,
    Position TargetPosition,
    float Speed,
    DateTimeOffset StartedAt
);

public sealed record CatMovementDto(
    long MovementVersion,
    string Action,
    Position StartPosition,
    Position TargetPosition,
    float Speed,
    DateTimeOffset StartedAt,
    string? TraceParent = null
);

public sealed record CatStateDto(
    int Health,
    int Hunger,
    int Happiness,
    DateTimeOffset DeathTime
);

public sealed record CatDto(
    Guid Id,
    Guid OwnerId,
    string Name,
    string Gender,
    string Breed,
    string CoatColor,
    string Character,
    CatCoefficients Coefficients,
    CatStateDto State,
    CatMovementDto Movement,
    bool IsAlive,
    string? TraceParent = null
);

