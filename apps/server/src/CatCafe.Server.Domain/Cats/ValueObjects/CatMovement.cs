using CatCafe.Server.Domain.Cats.Enums;

namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatMovement(
    long MovementVersion,
    CatActionType Action,
    Position StartPosition,
    Position TargetPosition,
    float Speed,
    DateTimeOffset StartedAt
)
{
    private CatMovement() : this(0, CatActionType.Stand, default, default, 0f, default)
    {
    }

    public bool IsMoving => Action == CatActionType.Walk && Speed > 0;

    public static CatMovement Stationary(Position position, CatActionType action = CatActionType.Stand) =>
        new(
            MovementVersion: 1,
            Action: action,
            StartPosition: position,
            TargetPosition: position,
            Speed: 0f,
            StartedAt: DateTimeOffset.UtcNow
        );
}

