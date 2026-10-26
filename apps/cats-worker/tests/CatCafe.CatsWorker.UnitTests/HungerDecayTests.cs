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
        // Arrange: сытый кот с коэффициентом сытости 2.0 (голодает в 2 раза медленнее)
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.0, 1.0, 2.0), DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(60); // 1 минута
        var ratePerSecond = 2.0 / 60.0; // 2% в минуту базово

        // Act
        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, hungerRatePerSecond: ratePerSecond);

        // Assert: за 1 минуту прирост 2% / 2.0 = 1%
        Assert.Equal(1.0, cat.Hunger, precision: 3);
        Assert.Equal(100.0, cat.Health);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHungerDecay_WhenHungerReaches100_StartsInflictingHealthDamage()
    {
        // Arrange: кот уже почти максимально голоден (Hunger = 99%)
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 99.0, 0.0, "TestInitialHunger", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60); // 1 минута
        var ratePerSecond = 10.0 / 60.0; // быстрый рост
        var damagePerSecond = 5.0 / 60.0; // 5% урона в минуту

        // Act
        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, ratePerSecond, damagePerSecond);

        // Assert: голод заклампился на 100%, здоровье уменьшилось на 5%
        Assert.Equal(100.0, cat.Hunger);
        Assert.Equal(95.0, cat.Health, precision: 3);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHungerDecay_WhenHealthReachesZeroFromStarvation_MarksAsDeadAndEmitsEvent()
    {
        // Arrange: кот при смерти от истощения (Health = 1%, Hunger = 100%)
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-99.0, 100.0, 0.0, "NearStarvationDeath", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var damagePerSecond = 5.0 / 60.0; // нанесет 5 урона при остатке 1

        // Act
        cat.ApplyHungerDecay(deltaTime, DateTimeOffset.UtcNow, starvationDamagePerSecond: damagePerSecond);

        // Assert: кот погиб от истощения
        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Starvation, cat.DeathReason);
        Assert.NotNull(cat.DiedAt);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(cat.Id, deathEvent.CatId);
        Assert.Equal(DeathReason.Starvation, deathEvent.Reason);
    }
}
