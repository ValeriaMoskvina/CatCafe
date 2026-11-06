using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.UnitTests;

public class PositionTests
{
    [Fact]
    public void DefaultStart_ReturnsTenTen()
    {
        var pos = Position.DefaultStart;

        Assert.Equal(10.0, pos.X);
        Assert.Equal(10.0, pos.Y);
    }

    [Fact]
    public void Zero_ReturnsZeroZero()
    {
        var pos = Position.Zero;

        Assert.Equal(0.0, pos.X);
        Assert.Equal(0.0, pos.Y);
    }

    [Fact]
    public void DistanceTo_CalculatesEuclideanDistanceCorrectly()
    {
        var p1 = new Position(0.0, 0.0);
        var p2 = new Position(3.0, 4.0);

        double distance = p1.DistanceTo(p2);

        Assert.Equal(5.0, distance, precision: 5);
    }

    [Fact]
    public void DistanceTo_SamePosition_ReturnsZero()
    {
        var p1 = new Position(15.5, 20.2);

        double distance = p1.DistanceTo(p1);

        Assert.Equal(0.0, distance, precision: 5);
    }

    [Theory]
    [InlineData(0.0, 0.0, 10.0, 10.0, 0.0, 0.0, 0.0)]
    [InlineData(0.0, 0.0, 10.0, 10.0, 0.5, 5.0, 5.0)]
    [InlineData(0.0, 0.0, 10.0, 10.0, 1.0, 10.0, 10.0)]
    [InlineData(0.0, 0.0, 10.0, 10.0, 1.5, 10.0, 10.0)]
    [InlineData(0.0, 0.0, 10.0, 10.0, -0.5, 0.0, 0.0)]
    public void Interpolate_CalculatesIntermediatePositionWithClampedFactor(
        double x1, double y1,
        double x2, double y2,
        double factor,
        double expectedX, double expectedY)
    {
        var p1 = new Position(x1, y1);
        var p2 = new Position(x2, y2);

        var result = Position.Interpolate(p1, p2, factor);

        Assert.Equal(expectedX, result.X, precision: 5);
        Assert.Equal(expectedY, result.Y, precision: 5);
    }
}
