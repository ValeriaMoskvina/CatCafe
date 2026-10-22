namespace CatCafe.CatsBrain.Domain.ValueObjects;

/// <summary>
/// Двумерные декартовы координаты объекта в метрах.
/// </summary>
public readonly record struct Position(double X, double Y)
{
    public static Position Zero => new(0.0, 0.0);

    /// <summary>
    /// Точка спавна кошек по умолчанию у входа в кафе (10, 10).
    /// </summary>
    public static Position DefaultStart => new(10.0, 10.0);

    public double DistanceTo(Position other)
    {
        double dx = X - other.X;
        double dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public static Position Interpolate(Position from, Position to, double factor)
    {
        double clampedFactor = Math.Clamp(factor, 0.0, 1.0);
        return new Position(
            from.X + (to.X - from.X) * clampedFactor,
            from.Y + (to.Y - from.Y) * clampedFactor
        );
    }
}
