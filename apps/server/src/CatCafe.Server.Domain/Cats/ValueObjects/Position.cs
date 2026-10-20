namespace CatCafe.Server.Domain.ValueObjects;

public struct Position
{
    public readonly float X;
    public readonly float Y;
    
    public Position(float x, float y)
    {
        this.X = x;
        this.Y = y;
    }
}
