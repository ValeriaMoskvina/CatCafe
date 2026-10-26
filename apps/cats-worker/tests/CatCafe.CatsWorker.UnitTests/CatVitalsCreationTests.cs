using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class CatVitalsCreationTests
{
    [Fact]
    public void Create_WithValidParameters_InitializesWithCorrectDefaultValues()
    {
        // Arrange
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(1.2, 0.8, 1.5);
        var now = DateTimeOffset.UtcNow;

        // Act
        var cat = CatVitals.Create(catId, coefficients, now);

        // Assert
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
        // Arrange
        var coefficients = CatCoefficients.Default;
        var now = DateTimeOffset.UtcNow;

        // Act & Assert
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
        // Arrange
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(tactility, happiness, satiety);
        var now = DateTimeOffset.UtcNow;

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => CatVitals.Create(catId, coefficients, now));
    }
}
