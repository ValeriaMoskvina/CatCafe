using CatCafe.Server.Domain.Cats.ValueObjects;

namespace CatCafe.Server.Application.Cafe.DTOs;

public sealed record CafeMapDto(
    Guid Id,
    float Width,
    float Height,
    Position EntrancePosition
);

