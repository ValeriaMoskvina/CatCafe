using CatCafe.Server.Api.Contracts.Cats;
using CatCafe.Server.Domain.Cats.Enums;

namespace CatCafe.Server.Api.Contracts.Cafe;

public sealed record CafeMapResponse(
    Guid Id,
    string Name,
    int Width,
    int Height
);

public sealed record CafeCatResponse(
    Guid Id,
    string Name,
    CatBreed Breed,
    CoatColor Color,
    Gender Gender,
    bool IsAlive,
    CatMovementDto Movement
);
