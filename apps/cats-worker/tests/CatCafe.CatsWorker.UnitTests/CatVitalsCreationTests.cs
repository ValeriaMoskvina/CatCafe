using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class CatVitalsCreationTests
{
    [Fact]
    public void Create_WithValidParameters_InitializesWithCorrectDefaultValues()
    {
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(1.2, 0.8, 1.5);
        var now = DateTimeOffset.UtcNow;

        var cat = CatVitals.Create(catId, coefficients, now);

        Assert.Equal(catId, cat.Id);
        Assert.Equal(100.0, cat.Health);
        Assert.Equal(0.0, cat.Hunger);
        Assert.Equal(100.0, cat.Happiness);
        Assert.True(cat.IsAlive);
        Assert.Null(cat.DeathReason);
        Assert.Null(cat.DiedAt);
        Assert.Equal(now, cat.LastUpdatedAt);
        Assert.Equal(coefficients, cat.Coefficients);
        Assert.Empty(cat.DomainEvents);
    }

    [Fact]
    public void Create_WithEmptyGuid_ThrowsArgumentException()
    {
        var coefficients = CatCoefficients.Default;
        var now = DateTimeOffset.UtcNow;

        Assert.Throws<ArgumentException>(() => CatVitals.Create(Guid.Empty, coefficients, now));
    }

    [Theory]
    [InlineData(0.0, 1.0, 1.0)]
    [InlineData(-0.5, 1.0, 1.0)]
    [InlineData(1.0, 0.0, 1.0)]
    [InlineData(1.0, -1.0, 1.0)]
    [InlineData(1.0, 1.0, 0.0)]
    [InlineData(1.0, 1.0, -0.1)]
    public void Create_WithNonPositiveCoefficients_ThrowsArgumentOutOfRangeException(double tactility, double happiness, double satiety)
    {
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(tactility, happiness, satiety);
        var now = DateTimeOffset.UtcNow;

        Assert.Throws<ArgumentOutOfRangeException>(() => CatVitals.Create(catId, coefficients, now));
    }

    [Fact]
    public void Restore_WithValidVitals_ClampsAndInitializesCorrectly()
    {
        var catId = Guid.NewGuid();
        var coefficients = CatCoefficients.Default;
        var now = DateTimeOffset.UtcNow;

        var cat = CatVitals.Restore(catId, coefficients, 120.0, -5.0, 42.0, now);

        Assert.Equal(100.0, cat.Health);
        Assert.Equal(0.0, cat.Hunger);
        Assert.Equal(42.0, cat.Happiness);
        Assert.True(cat.IsAlive);
        Assert.Null(cat.DeathReason);
        Assert.Null(cat.DiedAt);
    }

    [Fact]
    public void Restore_WithZeroHealth_MarksCatDead()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var cat = CatVitals.Restore(catId, CatCoefficients.Default, 0.0, 80.0, 10.0, now);

        Assert.Equal(0.0, cat.Health);
        Assert.False(cat.IsAlive);
        Assert.Equal(Domain.Enums.DeathReason.Starvation, cat.DeathReason);
        Assert.Equal(now, cat.DiedAt);
    }
}
