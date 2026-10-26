using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class TickTests
{
    [Fact]
    public void Tick_WhenStatsChange_EmitsCatVitalsUpdatedDomainEvent()
    {
        // Arrange
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(30);
        var now = DateTimeOffset.UtcNow.AddSeconds(30);

        // Act
        cat.Tick(deltaTime, now);

        // Assert: голод вырос, счастье упало, событие сгенерировано
        Assert.True(cat.Hunger > 0.0);
        Assert.True(cat.Happiness < 100.0);

        var updateEvent = Assert.Single(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        Assert.Equal(cat.Id, updateEvent.CatId);
        Assert.Equal(cat.Health, updateEvent.Health);
        Assert.Equal(cat.Hunger, updateEvent.Hunger);
        Assert.Equal(cat.Happiness, updateEvent.Happiness);
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllAccumulatedEvents()
    {
        // Arrange
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.Tick(TimeSpan.FromSeconds(30), DateTimeOffset.UtcNow);
        Assert.NotEmpty(cat.DomainEvents);

        // Act
        cat.ClearDomainEvents();

        // Assert
        Assert.Empty(cat.DomainEvents);
    }
}
