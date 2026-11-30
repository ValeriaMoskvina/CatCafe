using CatCafe.CatsBrain.Application.Configuration;
using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Services;
using CatCafe.CatsBrain.Domain.Entities;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.CatsBrain.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CatCafe.CatsBrain.UnitTests;

public class SimulationEngineTests
{
    [Fact]
    public async Task HandleCatCreatedAsync_ValidEvent_AddsCatAndPublishesInitialMovement()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var engine = new SimulationEngine(publisher, logger);

        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();
        var @event = new CatCreatedIntegrationEvent(
            catId,
            Guid.NewGuid(),
            "Whiskers",
            "Siamese",
            "Cream",
            "Male",
            CatCharacter.Friendly,
            CatCoefficients.Default,
            new Position(10, 10),
            now
        );

        await engine.HandleCatCreatedAsync(@event);

        Assert.Single(publisher.PublishedMovements);
        var movement = publisher.PublishedMovements[0];
        Assert.Equal(catId, movement.CatId);
        Assert.Equal(CatActionType.Stand, movement.Action);
        Assert.True(movement.MovementVersion >= 1);
        Assert.Equal(new Position(10, 10), movement.StartPosition);
        Assert.Equal(new Position(10, 10), movement.TargetPosition);
        Assert.Equal(0.0, movement.Speed);
    }

    [Fact]
    public async Task HandleCatCreatedAsync_NullEvent_ThrowsArgumentNullException()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var engine = new SimulationEngine(publisher, logger);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            engine.HandleCatCreatedAsync(null!));
    }

    [Fact]
    public async Task HandleUserPetAsync_TriggersPetAndFlushesEvents()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var engine = new SimulationEngine(publisher, logger);

        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();
        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catId,
            Guid.NewGuid(),
            "Barsik",
            "Siberian",
            "Grey",
            "Male",
            CatCharacter.Normal,
            new CatCoefficients(1.3, 1.0, 1.0),
            new Position(10, 10),
            now
        ));

        publisher.PublishedMovements.Clear();

        var petEvent = new UserPetIntegrationEvent(catId, Guid.NewGuid(), now.AddSeconds(1));
        await engine.HandleUserPetAsync(petEvent);

        Assert.Contains(publisher.PublishedActionsStarted, a => a.CatId == catId && a.Action == CatActionType.Pet);
        Assert.DoesNotContain(publisher.PublishedVitalsEffects, v => v.CatId == catId && v.Reason == "PlayerPet");
    }

    [Fact]
    public async Task HandleUserFeedAsync_TriggersEatAndFlushesEvents()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var engine = new SimulationEngine(publisher, logger);

        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();
        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catId,
            Guid.NewGuid(),
            "Murka",
            "Bengal",
            "Spotted",
            "Female",
            CatCharacter.Normal,
            new CatCoefficients(1.0, 1.2, 1.4),
            new Position(10, 10),
            now
        ));

        publisher.PublishedMovements.Clear();

        var feedEvent = new UserFeedIntegrationEvent(catId, Guid.NewGuid(), now.AddSeconds(1));
        await engine.HandleUserFeedAsync(feedEvent);

        Assert.Contains(publisher.PublishedActionsStarted, a => a.CatId == catId && a.Action == CatActionType.Eat);
        Assert.DoesNotContain(publisher.PublishedVitalsEffects, v => v.CatId == catId && v.Reason == "EatingFood");
    }

    [Fact]
    public async Task HandleCatDiedAsync_RemovesCatFromSimulation()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var engine = new SimulationEngine(publisher, logger, room);

        var catId = Guid.NewGuid();
        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catId,
            Guid.NewGuid(),
            "Felix",
            "Mixed",
            "Black",
            "Male",
            CatCharacter.Normal,
            CatCoefficients.Default,
            new Position(10, 10),
            DateTimeOffset.UtcNow
        ));

        Assert.True(room.TryGetCat(catId, out _));

        await engine.HandleCatDiedAsync(catId);

        Assert.False(room.TryGetCat(catId, out _));
    }

    [Fact]
    public async Task TickAsync_AdvancesSimulationAndPublishesEncounters()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var engine = new SimulationEngine(publisher, logger, room);

        var now = DateTimeOffset.UtcNow;
        var catAId = Guid.NewGuid();
        var catBId = Guid.NewGuid();

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catAId, Guid.NewGuid(), "Aggro", "Mixed", "Red", "Male",
            CatCharacter.Aggressive, CatCoefficients.Default, new Position(10, 10), now));

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catBId, Guid.NewGuid(), "Friend", "Mixed", "White", "Female",
            CatCharacter.Friendly, CatCoefficients.Default, new Position(11, 10), now));

        publisher.PublishedActionsStarted.Clear();
        publisher.PublishedVitalsEffects.Clear();

        await engine.TickAsync(now);

        Assert.Contains(publisher.PublishedActionsStarted, a => a.CatId == catAId && a.Action == CatActionType.Fight);
        Assert.Contains(publisher.PublishedActionsStarted, a => a.CatId == catBId && a.Action == CatActionType.Fight);
        Assert.Contains(publisher.PublishedVitalsEffects, v => v.Reason == "FightDamage");
    }

    [Fact]
    public async Task TickAsync_WhenRandomFightDamageFalse_InflictsFixedDamage()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var featureFlags = Microsoft.Extensions.Options.Options.Create(new FeatureFlagsOptions
        {
            RandomFightDamage = false
        });
        var engine = new SimulationEngine(publisher, logger, room, featureFlags: featureFlags);

        var now = DateTimeOffset.UtcNow;
        var catAId = Guid.NewGuid();
        var catBId = Guid.NewGuid();

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catAId, Guid.NewGuid(), "Aggro", "Mixed", "Red", "Male",
            CatCharacter.Aggressive, CatCoefficients.Default, new Position(10, 10), now));

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catBId, Guid.NewGuid(), "Friend", "Mixed", "White", "Female",
            CatCharacter.Friendly, CatCoefficients.Default, new Position(11, 10), now));

        publisher.PublishedVitalsEffects.Clear();

        await engine.TickAsync(now);

        var fightDamages = publisher.PublishedVitalsEffects.Where(v => v.Reason == "FightDamage").ToList();
        Assert.NotEmpty(fightDamages);
        Assert.All(fightDamages, v => Assert.Equal(-20.0, v.DeltaHealth));
    }

    [Fact]
    public async Task TickAsync_WhenRandomFightDamageTrue_InflictsRandomDamageInRange()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var featureFlags = Microsoft.Extensions.Options.Options.Create(new FeatureFlagsOptions
        {
            RandomFightDamage = true
        });
        var engine = new SimulationEngine(publisher, logger, room, featureFlags: featureFlags);

        var now = DateTimeOffset.UtcNow;
        var catAId = Guid.NewGuid();
        var catBId = Guid.NewGuid();

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catAId, Guid.NewGuid(), "Aggro", "Mixed", "Red", "Male",
            CatCharacter.Aggressive, CatCoefficients.Default, new Position(10, 10), now));

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catBId, Guid.NewGuid(), "Friend", "Mixed", "White", "Female",
            CatCharacter.Friendly, CatCoefficients.Default, new Position(11, 10), now));

        publisher.PublishedVitalsEffects.Clear();

        await engine.TickAsync(now);

        var fightDamages = publisher.PublishedVitalsEffects.Where(v => v.Reason == "FightDamage").ToList();
        Assert.NotEmpty(fightDamages);
        Assert.All(fightDamages, v => Assert.InRange(v.DeltaHealth, -30.0, -5.0));
    }

    [Fact]
    public async Task TickAsync_WhenFastCatSpeedFalse_UsesDefaultSpeed()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var featureFlags = Microsoft.Extensions.Options.Options.Create(new FeatureFlagsOptions
        {
            FastCatSpeed = false
        });
        var engine = new SimulationEngine(publisher, logger, room, featureFlags: featureFlags);

        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catId, Guid.NewGuid(), "Friend", "Mixed", "White", "Female",
            CatCharacter.Friendly, CatCoefficients.Default, new Position(10, 10), now));

        publisher.PublishedMovements.Clear();

        await engine.TickAsync(now.AddSeconds(15.0));

        var movement = publisher.PublishedMovements.FirstOrDefault(m => m.CatId == catId && m.Action == CatActionType.Walk);
        Assert.NotNull(movement);
        Assert.InRange(movement.Speed, 1.2, 1.8);
    }

    [Fact]
    public async Task TickAsync_WhenFastCatSpeedTrue_AppliesSpeedMultiplier()
    {
        var publisher = new TestCatEventsPublisher();
        var logger = NullLogger<SimulationEngine>.Instance;
        var room = Room.Create(Guid.NewGuid());
        var featureFlags = Microsoft.Extensions.Options.Options.Create(new FeatureFlagsOptions
        {
            FastCatSpeed = true,
            FastCatSpeedMultiplier = 3.0
        });
        var engine = new SimulationEngine(publisher, logger, room, featureFlags: featureFlags);

        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();

        await engine.HandleCatCreatedAsync(new CatCreatedIntegrationEvent(
            catId, Guid.NewGuid(), "Friend", "Mixed", "White", "Female",
            CatCharacter.Friendly, CatCoefficients.Default, new Position(10, 10), now));

        publisher.PublishedMovements.Clear();

        await engine.TickAsync(now.AddSeconds(15.0));

        var movement = publisher.PublishedMovements.FirstOrDefault(m => m.CatId == catId && m.Action == CatActionType.Walk);
        Assert.NotNull(movement);
        Assert.InRange(movement.Speed, 1.2 * 3.0, 1.8 * 3.0);
    }
}
