namespace CatCafe.CatsBrain.Domain.ValueObjects;

public readonly record struct CatMovement(
    Position StartPosition,
    Position TargetPosition,
    double Speed,
    DateTimeOffset StartedAt,
    long MovementVersion
)
{
    public static CatMovement Standing(Position position, DateTimeOffset now, long version) =>
        new(position, position, 0.0, now, version);

    public Position CalculateCurrentPosition(DateTimeOffset now)
    {
        double distance = StartPosition.DistanceTo(TargetPosition);
        if (distance <= 0.0001 || Speed <= 0.0001)
        {
            return TargetPosition;
        }

        double elapsedSeconds = (now - StartedAt).TotalSeconds;
        if (elapsedSeconds <= 0.0)
        {
            return StartPosition;
        }

        double traveledDistance = Speed * elapsedSeconds;
        if (traveledDistance >= distance)
        {
            return TargetPosition;
        }

        double factor = traveledDistance / distance;
        return Position.Interpolate(StartPosition, TargetPosition, factor);
    }

    public bool HasReachedTarget(DateTimeOffset now)
    {
        double distance = StartPosition.DistanceTo(TargetPosition);
        if (distance <= 0.0001 || Speed <= 0.0001)
        {
            return true;
        }

        double elapsedSeconds = (now - StartedAt).TotalSeconds;
        return (Speed * elapsedSeconds) >= distance;
    }
}
