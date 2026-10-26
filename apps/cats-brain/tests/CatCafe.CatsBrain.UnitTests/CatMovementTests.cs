using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.UnitTests;

public class CatMovementTests
{
    [Fact]
    public void Standing_CreatesZeroSpeedMovementWithIdenticalPositions()
    {
        var pos = new Position(10.0, 10.0);
        var now = DateTimeOffset.UtcNow;

        var movement = CatMovement.Standing(pos, now, 1);

        Assert.Equal(pos, movement.StartPosition);
        Assert.Equal(pos, movement.TargetPosition);
        Assert.Equal(0.0, movement.Speed);
        Assert.Equal(now, movement.StartedAt);
        Assert.Equal(1, movement.MovementVersion);
    }

    [Fact]
    public void CalculateCurrentPosition_AtStartTime_ReturnsStartPosition()
    {
        var start = new Position(10.0, 10.0);
        var target = new Position(30.0, 10.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        var current = movement.CalculateCurrentPosition(now);

        Assert.Equal(start.X, current.X, precision: 5);
        Assert.Equal(start.Y, current.Y, precision: 5);
    }

    [Fact]
    public void CalculateCurrentPosition_HalfwayThrough_ReturnsMidpoint()
    {
        var start = new Position(0.0, 0.0);
        var target = new Position(10.0, 0.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        var halfwayTime = now.AddSeconds(2.5);
        var current = movement.CalculateCurrentPosition(halfwayTime);

        Assert.Equal(5.0, current.X, precision: 5);
        Assert.Equal(0.0, current.Y, precision: 5);
    }

    [Fact]
    public void CalculateCurrentPosition_AfterArrival_ReturnsTargetPosition()
    {
        var start = new Position(10.0, 10.0);
        var target = new Position(20.0, 10.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        var afterArrivalTime = now.AddSeconds(10.0);
        var current = movement.CalculateCurrentPosition(afterArrivalTime);

        Assert.Equal(target.X, current.X, precision: 5);
        Assert.Equal(target.Y, current.Y, precision: 5);
    }

    [Fact]
    public void CalculateCurrentPosition_WhenSpeedIsZero_ReturnsTargetPosition()
    {
        var start = new Position(10.0, 10.0);
        var target = new Position(10.0, 10.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 0.0, now, 1);

        var current = movement.CalculateCurrentPosition(now.AddSeconds(5.0));

        Assert.Equal(target.X, current.X, precision: 5);
        Assert.Equal(target.Y, current.Y, precision: 5);
    }

    [Fact]
    public void HasReachedTarget_BeforeArrival_ReturnsFalse()
    {
        var start = new Position(0.0, 0.0);
        var target = new Position(10.0, 0.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        bool reached = movement.HasReachedTarget(now.AddSeconds(2.0));

        Assert.False(reached);
    }

    [Fact]
    public void HasReachedTarget_AtExactArrivalTime_ReturnsTrue()
    {
        var start = new Position(0.0, 0.0);
        var target = new Position(10.0, 0.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        bool reached = movement.HasReachedTarget(now.AddSeconds(5.0));

        Assert.True(reached);
    }

    [Fact]
    public void HasReachedTarget_AfterArrivalTime_ReturnsTrue()
    {
        var start = new Position(0.0, 0.0);
        var target = new Position(10.0, 0.0);
        var now = DateTimeOffset.UtcNow;
        var movement = new CatMovement(start, target, 2.0, now, 1);

        bool reached = movement.HasReachedTarget(now.AddSeconds(8.0));

        Assert.True(reached);
    }
}
