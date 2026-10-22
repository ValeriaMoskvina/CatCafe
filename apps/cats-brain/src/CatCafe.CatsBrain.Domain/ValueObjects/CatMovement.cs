namespace CatCafe.CatsBrain.Domain.ValueObjects;

/// <summary>
/// Вектор прямолинейного движения кота (Dead Reckoning).
/// Передается на сервер и фронтенд только при старте/смене пути или остановке.
/// </summary>
public readonly record struct CatMovement(
    Position StartPosition,
    Position TargetPosition,
    double Speed,
    DateTimeOffset StartedAt,
    long MovementVersion
)
{
    /// <summary>
    /// Статическое неподвижное состояние (Stand) в заданной точке.
    /// </summary>
    public static CatMovement Standing(Position position, DateTimeOffset now, long version) =>
        new(position, position, 0.0, now, version);

    /// <summary>
    /// Расчет текущей интерполированной позиции в момент времени <paramref name="now"/> по формуле прямой:
    /// P(t) = P_start + (P_target - P_start) / ||P_target - P_start|| * v * (t - t_start).
    /// </summary>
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

    /// <summary>
    /// Проверка, завершилось ли движение к моменту <paramref name="now"/>.
    /// </summary>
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
