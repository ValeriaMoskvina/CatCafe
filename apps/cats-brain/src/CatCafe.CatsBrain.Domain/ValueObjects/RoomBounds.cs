namespace CatCafe.CatsBrain.Domain.ValueObjects;

/// <summary>
/// Границы помещения в плоскости (X, Y).
/// </summary>
public readonly record struct RoomBounds(double MinX, double MaxX, double MinY, double MaxY)
{
    public static RoomBounds Default => new(0, 10, 0, 10);

    public bool Contains(Position position)
    {
        return position.X >= MinX && position.X <= MaxX &&
               position.Y >= MinY && position.Y <= MaxY;
    }

    public Position Clamp(Position position)
    {
        double clampedX = Math.Clamp(position.X, MinX, MaxX);
        double clampedY = Math.Clamp(position.Y, MinY, MaxY);
        return new Position(clampedX, clampedY);
    }
}
