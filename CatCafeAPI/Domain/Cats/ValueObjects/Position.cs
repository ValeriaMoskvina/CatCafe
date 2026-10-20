namespace CatCafeAPI.Domain.ValueObjects;

public struct Position
{
    public readonly float X;
    public readonly float Y;
    
    Position(float x, float y)
    {
        this.X = x;
        this.Y = y;
    }
}