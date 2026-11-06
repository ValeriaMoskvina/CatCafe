using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class HappinessDecayTests
{
    [Fact]
    public void ApplyHappinessDecay_DecreasesHappiness_ProportionalToHappinessCoefficient()
    {
        // Arrange: кот с коэффициентом радости 1.5 (настроение падает в 1.5 раза медленнее)
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.0, 1.5, 1.0), DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(60); // 1 минута
        var decayRate = 1.5 / 60.0; // 1.5% в минуту базово

        // Act
        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, happinessDecayRatePerSecond: decayRate);

        // Assert: падение на 1.5% / 1.5 = 1.0% -> счастье стало 99.0%
        Assert.Equal(99.0, cat.Happiness, precision: 3);
        Assert.Equal(100.0, cat.Health);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHappinessDecay_WhenHappinessReachesZero_InflictsDepressionHealthDamage()
    {
        // Arrange: несчастный кот (Happiness = 0%)
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 0.0, -100.0, "MakeUnhappy", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60); // 1 минута
        var depressionDamageRate = 10.0 / 60.0; // 10% урона в минуту

        // Act: тоска смертельна, кот теряет здоровье
        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, depressionDamagePerSecond: depressionDamageRate);

        // Assert: здоровье упало на 10%
        Assert.Equal(0.0, cat.Happiness);
        Assert.Equal(90.0, cat.Health, precision: 3);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHappinessDecay_WhenHealthReachesZeroFromDepression_MarksAsDeadFromDepression()
    {
        // Arrange: кот на грани гибели от тоски (Health = 2%, Happiness = 0%)
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-98.0, 0.0, -100.0, "CriticalDepression", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var depressionDamageRate = 5.0 / 60.0; // нанесет 5 урона при остатке 2

        // Act
        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, depressionDamagePerSecond: depressionDamageRate);

        // Assert: кот погиб от тоски
        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Depression, cat.DeathReason);
        Assert.NotNull(cat.DiedAt);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(DeathReason.Depression, deathEvent.Reason);
    }
}
