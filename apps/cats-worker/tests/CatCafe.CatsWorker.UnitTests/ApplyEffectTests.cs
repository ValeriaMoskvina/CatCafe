using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.UnitTests;

public class ApplyEffectTests
{
    [Fact]
    public void ApplyEffect_PlayerPet_MultipliesHappinessByTactilityCoefficient()
    {
        // Arrange: тактильный кот с K_tactility = 1.5 (на 50% больше радости от рук человека)
        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.5, 1.0, 1.0), DateTimeOffset.UtcNow);
        cat.ApplyEffect(0.0, 0.0, -50.0, "MakeUnhappy", DateTimeOffset.UtcNow); // Happiness = 50%
        cat.ClearDomainEvents();

        // Act: погладили кота с базовой дельтой +10
        cat.ApplyEffect(0.0, 0.0, 10.0, "PlayerPet", DateTimeOffset.UtcNow);

        // Assert: 50 + (10 * 1.5) = 65%
        Assert.Equal(65.0, cat.Happiness, precision: 3);

        var updatedEvent = Assert.Single(cat.DomainEvents.OfType<CatVitalsUpdatedDomainEvent>());
        Assert.Equal(65.0, updatedEvent.Happiness);
    }

    [Fact]
    public void ApplyEffect_ClampsStatsWithinZeroAndHundred()
    {
        // Arrange
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        // Act: попытка добавить 50 к здоровью (и так 100) и отнять 50 от голода (и так 0)
        cat.ApplyEffect(50.0, -50.0, 50.0, "Overheal", DateTimeOffset.UtcNow);

        // Assert: закламплено в 100 и 0
        Assert.Equal(100.0, cat.Health);
        Assert.Equal(0.0, cat.Hunger);
        Assert.Equal(100.0, cat.Happiness);
    }

    [Fact]
    public void ApplyEffect_FightDamage_InflictsDamageAndKillsWithInjuriesWhenHealthReachesZero()
    {
        // Arrange: кот получает смертельный урон в драке
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        // Act: нанесли 120 урона
        cat.ApplyEffect(-120.0, 0.0, -30.0, "FightDamage", DateTimeOffset.UtcNow);

        // Assert: погиб от полученных травм
        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Equal(DeathReason.Injuries, cat.DeathReason);

        var deathEvent = Assert.Single(cat.DomainEvents.OfType<CatDiedDomainEvent>());
        Assert.Equal(DeathReason.Injuries, deathEvent.Reason);
    }

    [Fact]
    public void ApplyEffect_WhenCatAlreadyDead_IgnoresAnyEffects()
    {
        // Arrange: мертвый кот
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        cat.ApplyEffect(-100.0, 0.0, 0.0, "Kill", DateTimeOffset.UtcNow);
        cat.ClearDomainEvents();

        // Act: попытка покормить или погладить мертвого кота
        cat.ApplyEffect(50.0, -50.0, 50.0, "PlayerPet", DateTimeOffset.UtcNow);

        // Assert: остался мертв, статы не изменились, событий нет
        Assert.False(cat.IsAlive);
        Assert.Equal(0.0, cat.Health);
        Assert.Empty(cat.DomainEvents);
    }
}
