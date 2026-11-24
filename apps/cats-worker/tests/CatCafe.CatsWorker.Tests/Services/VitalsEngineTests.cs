using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Application.Services;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CatCafe.CatsWorker.Tests.Services;

public class VitalsEngineTests
{
    private readonly Mock<ICatVitalsPublisher> _publisherMock;
    private readonly VitalsEngine _engine;

    public VitalsEngineTests()
    {
        _publisherMock = new Mock<ICatVitalsPublisher>();
        _engine = new VitalsEngine(_publisherMock.Object, NullLogger<VitalsEngine>.Instance);
    }

    [Fact]
    public async Task HandleCatCreatedAsync_RegistersCat_AndPublishesInitialState()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var @event = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        );

        await _engine.HandleCatCreatedAsync(@event);

        Assert.Single(_engine.Cats);
        var cat = _engine.Cats.First();
        Assert.Equal(catId, cat.Id);
        Assert.Equal(100.0, cat.Health);
        Assert.Equal(0.0, cat.Hunger);
        Assert.Equal(100.0, cat.Happiness);
        Assert.True(cat.IsAlive);

        _publisherMock.Verify(x => x.PublishStateUpdatedAsync(
            It.Is<CatStateUpdatedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.Health == 100 &&
                e.Hunger == 0 &&
                e.Happiness == 100 &&
                e.DeathTime != null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleCatFedAsync_ReducesHunger_AndPublishesState()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Test",
            0,
            50,
            -20,
            now
        ));

        _publisherMock.Invocations.Clear();

        var fedEvent = new CatFedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            now.AddMinutes(5)
        );

        await _engine.HandleCatFedAsync(fedEvent);

        var cat = _engine.Cats.First(c => c.Id == catId);
        Assert.Equal(20.0, cat.Hunger);
        Assert.Equal(90.0, cat.Happiness);

        _publisherMock.Verify(x => x.PublishStateUpdatedAsync(
            It.Is<CatStateUpdatedIntegrationEvent>(e => e.CatId == catId && e.Hunger == 20),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleCatFedAsync_AppliesSatietyAndHappinessCoefficients_AndIsIdempotentByEventId()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Barsik",
            "British",
            "Orange",
            "Male",
            "Friendly",
            new CatCoefficientsDto(Tactility: 1.5f, Happiness: 1.2f, Satiety: 1.5f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Setup",
            DeltaHealth: 0,
            DeltaHunger: 80,
            DeltaHappiness: -40,
            OccurredOn: now
        ));

        _publisherMock.Invocations.Clear();

        var fedEvent = new CatFedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            UserId: Guid.NewGuid(),
            OccurredOn: now.AddMinutes(1)
        );

        await _engine.HandleCatFedAsync(fedEvent);
        await _engine.HandleCatFedAsync(fedEvent); // Duplicate delivery with same EventId

        var cat = _engine.Cats.First(c => c.Id == catId);
        // Hunger: 80 - (30 * 1.5) = 35; Happiness: 60 + (10 * 1.2) = 72
        Assert.Equal(35.0, cat.Hunger, precision: 2);
        Assert.Equal(72.0, cat.Happiness, precision: 2);

        _publisherMock.Verify(x => x.PublishStateUpdatedAsync(
            It.Is<CatStateUpdatedIntegrationEvent>(e => e.CatId == catId && e.Hunger == 35 && e.Happiness == 72),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleCatPettedAsync_IncreasesHappiness_AndPublishesState()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.2f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Sadness",
            0,
            0,
            -40,
            now
        ));

        _publisherMock.Invocations.Clear();

        var pettedEvent = new CatPettedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            now.AddMinutes(5)
        );

        await _engine.HandleCatPettedAsync(pettedEvent);

        var cat = _engine.Cats.First(c => c.Id == catId);
        Assert.True(cat.Happiness > 60.0);

        _publisherMock.Verify(x => x.PublishStateUpdatedAsync(
            It.Is<CatStateUpdatedIntegrationEvent>(e => e.CatId == catId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleVitalsEffectAsync_IsIdempotentByActionId()
    {
        var catId = Guid.NewGuid();
        var actionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        _publisherMock.Invocations.Clear();

        var effect = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            actionId,
            "FightDamage",
            -20,
            0,
            0,
            now
        );

        await _engine.HandleVitalsEffectAsync(effect);

        var duplicateEffect = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            actionId,
            "FightDamage",
            -20,
            0,
            0,
            now
        );

        await _engine.HandleVitalsEffectAsync(duplicateEffect);

        var cat = _engine.Cats.First(c => c.Id == catId);
        Assert.Equal(80.0, cat.Health);

        _publisherMock.Verify(x => x.PublishStateUpdatedAsync(
            It.Is<CatStateUpdatedIntegrationEvent>(e => e.CatId == catId && e.Health == 80),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleActionChangedAsync_Fight_DamagesBothCats_AndIsIdempotent()
    {
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var actionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            actorId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            targetId,
            Guid.NewGuid(),
            "Felix",
            "British",
            "Black",
            "Male",
            "Aggressive",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        _publisherMock.Invocations.Clear();

        var fightEvent = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            actionId,
            "enc-1",
            actorId,
            targetId,
            "Fight",
            1,
            now
        );

        await _engine.HandleActionChangedAsync(fightEvent);

        var actor = _engine.Cats.First(c => c.Id == actorId);
        var target = _engine.Cats.First(c => c.Id == targetId);
        Assert.Equal(90.0, actor.Health);
        Assert.Equal(90.0, target.Health);

        await _engine.HandleActionChangedAsync(fightEvent);
        Assert.Equal(90.0, actor.Health);
        Assert.Equal(90.0, target.Health);
    }

    [Fact]
    public async Task HandleActionChangedAsync_Lick_BoostsHappiness()
    {
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var actionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            actorId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            targetId,
            Guid.NewGuid(),
            "Felix",
            "British",
            "Black",
            "Male",
            "Aggressive",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(), actorId, Guid.NewGuid(), "Drop", 0, 0, -30, now));
        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(), targetId, Guid.NewGuid(), "Drop", 0, 0, -30, now));

        var lickEvent = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            actionId,
            "enc-2",
            actorId,
            targetId,
            "Lick",
            2,
            now
        );

        await _engine.HandleActionChangedAsync(lickEvent);

        var actor = _engine.Cats.First(c => c.Id == actorId);
        var target = _engine.Cats.First(c => c.Id == targetId);
        Assert.Equal(80.0, actor.Happiness);
        Assert.Equal(80.0, target.Happiness);
    }

    [Fact]
    public async Task TickAsync_FatalDamage_EmitsCatDiedIntegrationEvent()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "FatalInjuries",
            -100,
            0,
            0,
            now
        ));

        _publisherMock.Verify(x => x.PublishCatDiedAsync(
            It.Is<CatDiedIntegrationEvent>(e => e.CatId == catId && e.DeathReason.Contains("Injuries")),
            It.IsAny<CancellationToken>()), Times.Once);

        var cat = _engine.Cats.First(c => c.Id == catId);
        Assert.False(cat.IsAlive);
    }

    [Fact]
    public async Task HandleActionChangedAndVitalsEffect_WithSameActionId_DamagesOnlyOnce()
    {
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var actionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            actorId,
            Guid.NewGuid(),
            "Tom",
            "British",
            "Blue",
            "Male",
            "Lazy",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            targetId,
            Guid.NewGuid(),
            "Felix",
            "British",
            "Black",
            "Male",
            "Aggressive",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10.0f, 10.0f),
            now
        ));

        _publisherMock.Invocations.Clear();

        var fightAction = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            actionId,
            "enc-combat",
            actorId,
            targetId,
            "Fight",
            1,
            now
        );
        await _engine.HandleActionChangedAsync(fightAction);

        var actor = _engine.Cats.First(c => c.Id == actorId);
        Assert.Equal(90.0, actor.Health);

        var duplicateVitalsEffect = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            actorId,
            actionId,
            "FightDamage",
            -20,
            0,
            0,
            now
        );
        await _engine.HandleVitalsEffectAsync(duplicateVitalsEffect);

        Assert.Equal(90.0, actor.Health);
    }

    [Fact]
    public async Task PruneDeadCats_RemovesDeadCatsOlderThanGracePeriod_LeavesAliveCatsUntouched()
    {
        var aliveCatId = Guid.NewGuid();
        var deadCatId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            aliveCatId,
            Guid.NewGuid(),
            "AliveCat",
            "British",
            "White",
            "Female",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(0.0f, 0.0f),
            now
        ));

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            deadCatId,
            Guid.NewGuid(),
            "DeadCat",
            "British",
            "Black",
            "Male",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(1.0f, 1.0f),
            now
        ));

        await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            deadCatId,
            Guid.NewGuid(),
            "FatalBlow",
            -100,
            0,
            0,
            now
        ));

        Assert.Equal(2, _engine.TrackedCatsCount);

        var prunedZero = _engine.PruneDeadCats(TimeSpan.FromMinutes(5), now);
        Assert.Equal(0, prunedZero);
        Assert.Equal(2, _engine.TrackedCatsCount);

        var prunedOne = _engine.PruneDeadCats(TimeSpan.FromMinutes(1), now.AddMinutes(2));
        Assert.Equal(1, prunedOne);
        Assert.Equal(1, _engine.TrackedCatsCount);
        Assert.True(_engine.TryGetCat(aliveCatId, out _));
        Assert.False(_engine.TryGetCat(deadCatId, out _));
    }

    [Fact]
    public async Task ProcessManyActionIds_DoesNotExceedCapacityLimit()
    {
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        await _engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "TestCat",
            "British",
            "Grey",
            "Male",
            "Normal",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(0.0f, 0.0f),
            now
        ));

        for (var i = 0; i < 2500; i++)
        {
            await _engine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
                Guid.NewGuid(),
                catId,
                Guid.NewGuid(),
                "MinorEffect",
                0,
                0,
                0,
                now
            ));
        }

        Assert.True(_engine.TrackedCatsCount == 1);
    }
}
