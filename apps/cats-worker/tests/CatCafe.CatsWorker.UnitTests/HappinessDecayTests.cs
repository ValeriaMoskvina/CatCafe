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
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.0, 1.5, 1.0), DateTimeOffset.UtcNow);
        var deltaTime = TimeSpan.FromSeconds(60);
        var decayRate = 1.5 / 60.0;

        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, happinessDecayRatePerSecond: decayRate);

        Assert.Equal(99.0, cat.Happiness, precision: 3);
        Assert.Equal(100.0, cat.Health);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHappinessDecay_WhenHappinessReachesZero_InflictsDepressionHealthDamage()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 0.0, -100.0, "MakeUnhappy", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var depressionDamageRate = 10.0 / 60.0;

        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, depressionDamagePerSecond: depressionDamageRate);

        Assert.Equal(0.0, cat.Happiness);
        Assert.Equal(90.0, cat.Health, precision: 3);
        Assert.True(cat.IsAlive);
    }

    [Fact]
    public void ApplyHappinessDecay_WhenHealthReachesZeroFromDepression_MarksAsDeadFromDepression()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-98.0, 0.0, -100.0, "CriticalDepression", DateTimeOffset.UtcNow);

        var deltaTime = TimeSpan.FromSeconds(60);
        var depressionDamageRate = 5.0 / 60.0;

        cat.ApplyHappinessDecay(deltaTime, DateTimeOffset.UtcNow, depressionDamagePerSecond: depressionDamageRate);

        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Depression, cat.DeathReason);
        Assert.NotNull(cat.DiedAt);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(DeathReason.Depression, deathEvent.Reason);
    }
}
