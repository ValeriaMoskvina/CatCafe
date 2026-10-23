using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class HungerDecayTests
{
    [Fact]
    public void ApplyHungerDecay_IncreasesHunger_ProportionalToSatiety()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.0, 1.0, 2.0), DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(60);
        var ratePerSecond = 2.0 / 60.0;

        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, hungerRatePerSecond: ratePerSecond);

        Assert.Equal(1.0, cat.Hunger, precision: 3);
        Assert.Equal(100.0, cat.Health);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHungerDecay_WhenHungerReaches100_StartsInflictingHealthDamage()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 99.0, 0.0, "TestInitialHunger", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var ratePerSecond = 10.0 / 60.0;
        var damagePerSecond = 5.0 / 60.0;

        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, ratePerSecond, damagePerSecond);

        Assert.Equal(100.0, cat.Hunger);
        Assert.Equal(95.0, cat.Health, precision: 3);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHungerDecay_WhenHealthReachesZeroFromStarvation_MarksAsDeadAndEmitsEvent()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-99.0, 100.0, 0.0, "NearStarvationDeath", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var damagePerSecond = 5.0 / 60.0;

        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, starvationDamagePerSecond: damagePerSecond);

        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Starvation, cat.DeathReason);
        Assert.NotNull(cat.DiedAt);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(cat.Id, deathEvent.CatId);
        Assert.Equal(DeathReason.Starvation, deathEvent.Reason);
    }
}
