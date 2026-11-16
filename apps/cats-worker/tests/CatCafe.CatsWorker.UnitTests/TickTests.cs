using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class TickTests
{
    [Fact]
    public void Tick_WhenStatsChange_EmitsCatVitalsUpdatedDomainEvent()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(30);
        var now = DateTimeOffset.UtcNow.AddSeconds(30);

        cat.Tick(deltaTime, now);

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
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.Tick(TimeSpan.FromSeconds(30), DateTimeOffset.UtcNow);
        Assert.NotEmpty(cat.DomainEvents);

        cat.ClearDomainEvents();

        Assert.Empty(cat.DomainEvents);
    }

    [Fact]
    public void Tick_WithSubIntegerStatChange_DoesNotEmitCatVitalsUpdatedDomainEvent()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(1);
        var now = DateTimeOffset.UtcNow.AddSeconds(1);

        cat.Tick(deltaTime, now);

        Assert.True(cat.Hunger > 0.0 && cat.Hunger < 0.5);
        Assert.True(cat.Happiness < 100.0 && cat.Happiness > 99.5);

        Assert.Empty(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
    }

    [Fact]
    public void Tick_WhenSubIntegerChangesAccumulateAcrossIntegerBoundary_EmitsCatVitalsUpdatedDomainEvent()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        for (var i = 1; i <= 14; i++)
        {
            now = now.AddSeconds(1);
            cat.Tick(TimeSpan.FromSeconds(1), now);
            Assert.Empty(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        }

        now = now.AddSeconds(1);
        cat.Tick(TimeSpan.FromSeconds(1), now);
        now = now.AddSeconds(1);
        cat.Tick(TimeSpan.FromSeconds(1), now);

        var updateEvent = Assert.Single(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        Assert.Equal(1, (int)Math.Round(updateEvent.Hunger));

        cat.ClearDomainEvents();
        now = now.AddSeconds(1);
        cat.Tick(TimeSpan.FromSeconds(1), now);
        Assert.Empty(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
    }

    [Fact]
    public void Tick_AfterApplyEffect_ThrottlesSubsequentSubIntegerTicks()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        cat.ApplyEffect(0.0, 50.0, -10.0, "TestEffect", now);
        Assert.Single(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        cat.ClearDomainEvents();

        now = now.AddSeconds(1);
        cat.Tick(TimeSpan.FromSeconds(1), now);
        Assert.Empty(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
    }
}
