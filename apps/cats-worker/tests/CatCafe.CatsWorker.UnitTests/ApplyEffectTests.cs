using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class ApplyEffectTests
{
    [Fact]
    public void ApplyEffect_PlayerPet_AppliesDeltaWithoutDoubleTactilityMultiplication()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.5, 1.0, 1.0), DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 0.0, -50.0, "MakeUnhappy", DateTimeOffset.UtcNow);
        cat.ClearDomainEvents();

        cat.ApplyEffect(0.0, 0.0, 10.0, "PlayerPet", DateTimeOffset.UtcNow);

        Assert.Equal(60.0, cat.Happiness, precision: 3);

        var updatedEvent = Assert.Single(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        Assert.Equal(60.0, updatedEvent.Happiness);
    }

    [Fact]
    public void ApplyEffect_ClampsStatsWithinZeroAndHundred()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        cat.ApplyEffect(50.0, -50.0, 50.0, "Overheal", DateTimeOffset.UtcNow);

        Assert.Equal(100.0, cat.Health);
        Assert.Equal(0.0, cat.Hunger);
        Assert.Equal(100.0, cat.Happiness);
    }

    [Fact]
    public void ApplyEffect_FightDamage_InflictsDamageAndKillsWithInjuriesWhenHealthReachesZero()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        cat.ApplyEffect(-120.0, 0.0, -30.0, "FightDamage", DateTimeOffset.UtcNow);

        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Injuries, cat.DeathReason);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(DeathReason.Injuries, deathEvent.Reason);
    }

    [Fact]
    public void ApplyEffect_WhenCatAlreadyDead_IgnoresAnyEffects()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-100.0, 0.0, 0.0, "Kill", DateTimeOffset.UtcNow);
        cat.ClearDomainEvents();

        cat.ApplyEffect(50.0, -50.0, 50.0, "PlayerPet", DateTimeOffset.UtcNow);

        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Empty(cat.DomainEvents);
    }
}
