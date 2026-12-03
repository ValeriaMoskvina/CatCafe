using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.CatsWorker.UnitTests.Mocks;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.CatsWorker.UnitTests;

public class VitalsEngineInteractionTests
{
    [Fact]
    public async Task HandleCatFedAsync_ReducesHungerAndIncreasesHappinessOncePerEventId()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Барсик",
            "British",
            "Grey",
            "Male",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 100,
            Hunger: 80,
            Happiness: 50
        ));

        var feedEvent = new CatFedIntegrationEvent(Guid.NewGuid(), catId, Guid.NewGuid(), now.AddSeconds(1));
        await engine.HandleCatFedAsync(feedEvent);
        await engine.HandleCatFedAsync(feedEvent);

        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(50.0, vitals.Hunger, precision: 2);
        Assert.Equal(60.0, vitals.Happiness, precision: 2);
    }

    [Fact]
    public async Task HandleCatPettedAsync_IncreasesHappinessByFifteenTimesTactility()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Пушок",
            "Sphynx",
            "White",
            "Male",
            "Affectionate",
            new CatCoefficientsDto(1.4f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 100,
            Hunger: 10,
            Happiness: 40
        ));

        var petEvent = new CatPettedIntegrationEvent(Guid.NewGuid(), catId, Guid.NewGuid(), now.AddSeconds(1));
        await engine.HandleCatPettedAsync(petEvent);

        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(40.0 + 15.0 * 1.4, vitals.Happiness, precision: 2);
    }

    [Fact]
    public async Task HandleVitalsEffectAsync_AppliesEffectOncePerActionId_AndPublishesDeathOnFatalDamage()
    {
        var publisher = new RecordingCatVitalsPublisher();
        var engine = new VitalsEngine(publisher, NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Том",
            "British",
            "Grey",
            "Male",
            "Aggressive",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now
        ));
        publisher.StateUpdates.Clear();

        var actionId = Guid.NewGuid();
        var damageEvent = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            actionId,
            "FightDamage",
            -10,
            5,
            -10,
            now.AddSeconds(1)
        );

        await engine.HandleVitalsEffectAsync(damageEvent);
        await engine.HandleVitalsEffectAsync(damageEvent);

        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(90.0, vitals.Health, precision: 2);
        Assert.Equal(5.0, vitals.Hunger, precision: 2);
        Assert.Equal(90.0, vitals.Happiness, precision: 2);
        Assert.Single(publisher.StateUpdates);

        var fatalEvent = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "FatalInjuries",
            -100,
            0,
            0,
            now.AddSeconds(2)
        );
        await engine.HandleVitalsEffectAsync(fatalEvent);

        Assert.False(vitals.IsAlive);
        var diedEvent = Assert.Single(publisher.Deaths);
        Assert.Equal(catId, diedEvent.CatId);
        Assert.Contains("Injuries", diedEvent.DeathReason);
    }

    [Fact]
    public async Task HandleActionChangedAsync_DoesNotMutateVitals_And_TryRemoveCat_RemovesTrackedCat()
    {
        var publisher = new RecordingCatVitalsPublisher();
        var engine = new VitalsEngine(publisher, NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Феликс",
            "Yard",
            "Black",
            "Male",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 100,
            Hunger: 10,
            Happiness: 80
        ));

        await engine.HandleActionChangedAsync(new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "enc-1",
            catId,
            Guid.NewGuid(),
            "Fight",
            1,
            now.AddSeconds(1)
        ));

        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(100.0, vitals.Health);
        Assert.Equal(80.0, vitals.Happiness);

        Assert.True(engine.TryRemoveCat(catId, out var removed));
        Assert.Same(vitals, removed);
        Assert.Equal(0, engine.TrackedCatsCount);

        var snapshot = new VitalsSnapshot(90.0, 20.0, 80.0, true);
        Assert.Equal(90.0, snapshot.Health);
        Assert.Equal(20.0, snapshot.Hunger);
        Assert.Equal(80.0, snapshot.Happiness);
        Assert.True(snapshot.IsAlive);
    }

    [Fact]
    public async Task InteractionHandlers_IgnoreUnknownOrDeadCats_And_TickAsyncEmitsDeathOnStarvation()
    {
        var publisher = new RecordingCatVitalsPublisher();
        var engine = new VitalsEngine(publisher, NullLogger<VitalsEngine>.Instance);
        var unknownCatId = Guid.NewGuid();
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await engine.HandleCatFedAsync(new CatFedIntegrationEvent(Guid.NewGuid(), unknownCatId, Guid.NewGuid(), now));
        await engine.HandleCatPettedAsync(new CatPettedIntegrationEvent(Guid.NewGuid(), unknownCatId, Guid.NewGuid(), now));
        await engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(Guid.NewGuid(), unknownCatId, Guid.NewGuid(), "Test", -10, 0, 0, now));

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Мурка",
            "British",
            "Orange",
            "Female",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 2,
            Hunger: 100,
            Happiness: 10
        ));

        await engine.TickAsync(TimeSpan.FromMinutes(1), now.AddMinutes(1));

        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.False(vitals.IsAlive);
        Assert.Single(publisher.Deaths);
        Assert.Contains(publisher.Deaths, d => d.CatId == catId && d.DeathReason == "Starvation");
    }
}
