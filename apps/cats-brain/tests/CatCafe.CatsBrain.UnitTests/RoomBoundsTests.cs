using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.UnitTests;

public class RoomBoundsTests
{
    [Fact]
    public void Default_HasExpectedDimensions()
    {
        var bounds = RoomBounds.Default;

        Assert.Equal(0.0, bounds.MinX);
        Assert.Equal(10.0, bounds.MaxX);
        Assert.Equal(0.0, bounds.MinY);
        Assert.Equal(10.0, bounds.MaxY);
    }

    [Theory]
    [InlineData(5.0, 5.0, true)]
    [InlineData(0.0, 0.0, true)]
    [InlineData(10.0, 10.0, true)]
    [InlineData(-1.0, 5.0, false)]
    [InlineData(5.0, -1.0, false)]
    [InlineData(11.0, 5.0, false)]
    [InlineData(5.0, 11.0, false)]
    public void Contains_ChecksCoordinatesCorrectly(double x, double y, bool expected)
    {
        var bounds = new RoomBounds(0.0, 10.0, 0.0, 10.0);
        var pos = new Position(x, y);

        bool contains = bounds.Contains(pos);

        Assert.Equal(expected, contains);
    }

    [Theory]
    [InlineData(5.0, 5.0, 5.0, 5.0)]
    [InlineData(-5.0, 5.0, 0.0, 5.0)]
    [InlineData(15.0, 5.0, 10.0, 5.0)]
    [InlineData(5.0, -5.0, 5.0, 0.0)]
    [InlineData(5.0, 15.0, 5.0, 10.0)]
    public void Clamp_RestrictsCoordinatesToRange(double inX, double inY, double outX, double outY)
    {
        var bounds = new RoomBounds(0.0, 10.0, 0.0, 10.0);
        var clamped = bounds.Clamp(new Position(inX, inY));

        Assert.Equal(outX, clamped.X);
        Assert.Equal(outY, clamped.Y);
    }
}
