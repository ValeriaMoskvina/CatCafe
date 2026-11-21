namespace CatCafe.Contracts.Models;

public sealed record CatMovementDto(
    long MovementVersion,
    string Action,
    PositionDto StartPosition,
    PositionDto TargetPosition,
    float Speed,
    DateTimeOffset StartedAt,
    Guid CatId = default,
    string? TraceParent = null);
