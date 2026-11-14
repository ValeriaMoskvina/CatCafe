using CatCafe.CatsBrain.Domain.Entities;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;
using Xunit;

namespace CatCafe.CatsBrain.UnitTests;

public class CatAgentTests
{
    [Fact]
    public void Create_WithValidParameters_InitializesCorrectState()
    {
        var id = Guid.NewGuid();
        var character = CatCharacter.Friendly;
        var coefficients = new CatCoefficients(1.2, 1.1, 0.9);
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);

        var cat = CatAgent.Create(id, character, coefficients, null, now);

        Assert.Equal(id, cat.Id);
        Assert.Equal(character, cat.Character);
        Assert.Equal(coefficients, cat.Coefficients);
        Assert.Equal(1, cat.MovementVersion);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(RendezvousState.None, cat.RendezvousState);
        Assert.Null(cat.EngagedWithCatId);
        Assert.Null(cat.RendezvousPoint);
        Assert.Null(cat.ActionExpiresAt);
        Assert.Equal(now, cat.ActionStartedAt);
        Assert.Empty(cat.DomainEvents);

        Assert.Equal(Position.DefaultStart, cat.Movement.StartPosition);
        Assert.Equal(Position.DefaultStart, cat.Movement.TargetPosition);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.Equal(now, cat.Movement.StartedAt);
        Assert.Equal(1, cat.Movement.MovementVersion);
    }

    [Fact]
    public void Create_WithCustomInitialPosition_UsesCustomPosition()
    {
        var id = Guid.NewGuid();
        var customPosition = new Position(42.5, 77.1);
        var now = DateTimeOffset.UtcNow;

        var cat = CatAgent.Create(id, CatCharacter.Normal, CatCoefficients.Default, customPosition, now);

        Assert.Equal(customPosition, cat.Movement.StartPosition);
        Assert.Equal(customPosition, cat.Movement.TargetPosition);
    }

    [Fact]
    public void Create_WithoutNow_SetsCurrentUtcTime()
    {
        var id = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;

        var cat = CatAgent.Create(id, CatCharacter.Aggressive, CatCoefficients.Default);

        var after = DateTimeOffset.UtcNow;
        Assert.InRange(cat.ActionStartedAt, before, after);
        Assert.InRange(cat.Movement.StartedAt, before, after);
    }

    [Fact]
    public void Create_EmptyGuid_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            CatAgent.Create(Guid.Empty, CatCharacter.Normal, CatCoefficients.Default));
    }

    [Fact]
    public void Create_InvalidCharacter_ThrowsArgumentOutOfRangeException()
    {
        var id = Guid.NewGuid();
        var invalidCharacter = (CatCharacter)999;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CatAgent.Create(id, invalidCharacter, CatCoefficients.Default));
    }

    [Theory]
    [InlineData(CatCharacter.Aggressive, 2.5, 3.5)]
    [InlineData(CatCharacter.Normal, 1.8, 2.2)]
    [InlineData(CatCharacter.Friendly, 1.2, 1.8)]
    public void Speed_OnRandomWalk_MatchesCharacterRange(CatCharacter character, double minSpeed, double maxSpeed)
    {
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < 15; i++)
        {
            var cat = CatAgent.Create(Guid.NewGuid(), character, CatCoefficients.Default, new Position(5, 5), now);
            cat.Tick(now);

            Assert.Equal(CatActionType.Walk, cat.CurrentAction);
            Assert.InRange(cat.Movement.Speed, minSpeed, maxSpeed);
        }
    }

    [Theory]
    [InlineData(CatCharacter.Aggressive, 3.0, 7.0)]
    [InlineData(CatCharacter.Normal, 5.0, 15.0)]
    [InlineData(CatCharacter.Friendly, 10.0, 25.0)]
    public void StandDuration_OnStop_MatchesCharacterRange(CatCharacter character, double minSeconds, double maxSeconds)
    {
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < 15; i++)
        {
            var cat = CatAgent.Create(Guid.NewGuid(), character, CatCoefficients.Default, new Position(0, 0), now);
            cat.StartWalking(new Position(10, 10), 2.0, now);
            cat.Stop(now.AddSeconds(1));

            Assert.Equal(CatActionType.Stand, cat.CurrentAction);
            Assert.NotNull(cat.ActionExpiresAt);
            var duration = (cat.ActionExpiresAt!.Value - cat.ActionStartedAt).TotalSeconds;
            Assert.InRange(duration, minSeconds, maxSeconds);
        }
    }

    [Fact]
    public void StartWalking_WithValidTargetAndSpeed_UpdatesStateAndEmitsEvents()
    {
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), now);
        cat.ClearDomainEvents();

        var target = new Position(10, 0);
        var speed = 2.0;

        cat.StartWalking(target, speed, now);

        Assert.Equal(2, cat.MovementVersion);
        Assert.Equal(CatActionType.Walk, cat.CurrentAction);
        Assert.Equal(new Position(0, 0), cat.Movement.StartPosition);
        Assert.Equal(target, cat.Movement.TargetPosition);
        Assert.Equal(speed, cat.Movement.Speed);
        Assert.Equal(now, cat.ActionStartedAt);
        Assert.Equal(now.AddSeconds(5), cat.ActionExpiresAt);

        Assert.Equal(2, cat.DomainEvents.Count);
        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Walk);
    }

    [Fact]
    public void StartWalking_WithZeroOrNegativeSpeed_ThrowsArgumentOutOfRangeException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.StartWalking(new Position(5, 5), 0.0, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.StartWalking(new Position(5, 5), -1.5, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Stop_WhenWalking_HaltsAtCurrentPositionAndTransitionsToStand()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), start);
        cat.StartWalking(new Position(10, 0), 2.0, start);
        cat.ClearDomainEvents();

        var stopTime = start.AddSeconds(2.5);
        cat.Stop(stopTime);

        Assert.Equal(3, cat.MovementVersion);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(new Position(5, 0), cat.Movement.StartPosition);
        Assert.Equal(new Position(5, 0), cat.Movement.TargetPosition);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.Equal(stopTime, cat.ActionStartedAt);
        Assert.NotNull(cat.ActionExpiresAt);

        Assert.Equal(3, cat.DomainEvents.Count);
        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Walk);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void Stop_WhenAlreadyStanding_IsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), now);
        cat.ClearDomainEvents();

        cat.Stop(now.AddSeconds(1));

        Assert.Equal(1, cat.MovementVersion);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Empty(cat.DomainEvents);
    }

    [Fact]
    public void Tick_WhenStandingAndActionExpiresAtIsNull_StartsWalkingWithinBounds()
    {
        var now = DateTimeOffset.UtcNow;
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), now);
        var bounds = new RoomBounds(0, 10, 0, 10);

        cat.Tick(now, bounds);

        Assert.Equal(CatActionType.Walk, cat.CurrentAction);
        Assert.Equal(2, cat.MovementVersion);
        Assert.True(bounds.Contains(cat.Movement.TargetPosition));
        Assert.True(cat.Movement.Speed > 0);
    }

    [Fact]
    public void Tick_WhenWalkingAndTargetNotReached_ContinuesWalking()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), start);
        cat.StartWalking(new Position(10, 0), 2.0, start);
        cat.ClearDomainEvents();

        cat.Tick(start.AddSeconds(2.0));

        Assert.Equal(CatActionType.Walk, cat.CurrentAction);
        Assert.Equal(2, cat.MovementVersion);
        Assert.Empty(cat.DomainEvents);
    }

    [Fact]
    public void Tick_WhenWalkingAndTargetReached_AutomaticallyTransitionsToStand()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), start);
        cat.StartWalking(new Position(10, 0), 2.0, start);
        cat.ClearDomainEvents();

        var arrivalTime = start.AddSeconds(5.0);
        cat.Tick(arrivalTime);

        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(3, cat.MovementVersion);
        Assert.Equal(new Position(10, 0), cat.Movement.StartPosition);
        Assert.Equal(new Position(10, 0), cat.Movement.TargetPosition);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.NotNull(cat.ActionExpiresAt);

        Assert.Equal(3, cat.DomainEvents.Count);
        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Walk);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void Pet_InterruptsWalking_TransitionsToPetAndEmitsVitalsEffect()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, new CatCoefficients(1.4, 1.0, 1.0), new Position(0, 0), start);
        cat.StartWalking(new Position(10, 0), 2.0, start);
        cat.ClearDomainEvents();

        var petTime = start.AddSeconds(2.0);
        var petDuration = TimeSpan.FromSeconds(3);
        cat.Pet(petTime, petDuration);

        Assert.Equal(3, cat.MovementVersion);
        Assert.Equal(CatActionType.Pet, cat.CurrentAction);
        Assert.Equal(new Position(4, 0), cat.Movement.StartPosition);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.Equal(petTime, cat.ActionStartedAt);
        Assert.Equal(petTime + petDuration, cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Walk);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Pet);

        var vitalsEffect = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single();
        Assert.Equal("PlayerPet", vitalsEffect.Reason);
        Assert.Equal(0.0, vitalsEffect.DeltaHealth);
        Assert.Equal(0.0, vitalsEffect.DeltaHunger);
        Assert.Equal(15.0 * 1.4, vitalsEffect.DeltaHappiness, precision: 2);
    }

    [Fact]
    public void Pet_WithZeroOrNegativeDuration_ThrowsArgumentOutOfRangeException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.Pet(DateTimeOffset.UtcNow, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.Pet(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(-2)));
    }

    [Fact]
    public void Feed_InterruptsWalking_TransitionsToEatAndEmitsVitalsEffect()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, new CatCoefficients(1.0, 1.2, 1.3), new Position(0, 0), start);
        cat.StartWalking(new Position(10, 0), 2.0, start);
        cat.ClearDomainEvents();

        var feedTime = start.AddSeconds(2.0);
        var feedDuration = TimeSpan.FromSeconds(5);
        cat.Feed(feedTime, feedDuration);

        Assert.Equal(3, cat.MovementVersion);
        Assert.Equal(CatActionType.Eat, cat.CurrentAction);
        Assert.Equal(new Position(4, 0), cat.Movement.StartPosition);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.Equal(feedTime, cat.ActionStartedAt);
        Assert.Equal(feedTime + feedDuration, cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Walk);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Eat);

        var vitalsEffect = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single();
        Assert.Equal("EatingFood", vitalsEffect.Reason);
        Assert.Equal(0.0, vitalsEffect.DeltaHealth);
        Assert.Equal(-30.0 * 1.3, vitalsEffect.DeltaHunger, precision: 2);
        Assert.Equal(10.0 * 1.2, vitalsEffect.DeltaHappiness, precision: 2);
    }

    [Fact]
    public void Feed_WithZeroOrNegativeDuration_ThrowsArgumentOutOfRangeException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.Feed(DateTimeOffset.UtcNow, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.Feed(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(-5)));
    }

    [Fact]
    public void Tick_WhenPetActionExpires_TransitionsBackToStand()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), start);
        var petDuration = TimeSpan.FromSeconds(3);
        cat.Pet(start, petDuration);
        cat.ClearDomainEvents();

        var expireTime = start.AddSeconds(3.0);
        cat.Tick(expireTime);

        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(expireTime, cat.ActionStartedAt);
        Assert.NotNull(cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Pet);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void Tick_WhenFeedActionExpires_TransitionsBackToStand()
    {
        var start = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), start);
        var feedDuration = TimeSpan.FromSeconds(5);
        cat.Feed(start, feedDuration);
        cat.ClearDomainEvents();

        var expireTime = start.AddSeconds(5.0);
        cat.Tick(expireTime);

        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(expireTime, cat.ActionStartedAt);
        Assert.NotNull(cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Eat);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Theory]
    [InlineData(CatCharacter.Aggressive, CatCharacter.Aggressive, CatActionType.Fight, 3.0, 5.0)]
    [InlineData(CatCharacter.Aggressive, CatCharacter.Normal, CatActionType.Fight, 3.0, 5.0)]
    [InlineData(CatCharacter.Aggressive, CatCharacter.Friendly, CatActionType.Fight, 3.0, 5.0)]
    [InlineData(CatCharacter.Normal, CatCharacter.Aggressive, CatActionType.Fight, 3.0, 5.0)]
    [InlineData(CatCharacter.Friendly, CatCharacter.Aggressive, CatActionType.Fight, 3.0, 5.0)]
    [InlineData(CatCharacter.Friendly, CatCharacter.Friendly, CatActionType.Lick, 4.0, 6.0)]
    [InlineData(CatCharacter.Friendly, CatCharacter.Normal, CatActionType.Lick, 4.0, 6.0)]
    [InlineData(CatCharacter.Normal, CatCharacter.Friendly, CatActionType.Lick, 4.0, 6.0)]
    [InlineData(CatCharacter.Normal, CatCharacter.Normal, CatActionType.Lick, 4.0, 6.0)]
    public void ResolveEncounter_AppliesCharacterMatrix(CatCharacter first, CatCharacter second, CatActionType expectedAction, double minDuration, double maxDuration)
    {
        for (var i = 0; i < 15; i++)
        {
            var (action, duration) = CatAgent.ResolveEncounter(first, second);
            Assert.Equal(expectedAction, action);
            Assert.InRange(duration.TotalSeconds, minDuration, maxDuration);
        }
    }

    [Fact]
    public void DetermineEncounterWith_NullOther_ThrowsArgumentNullException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentNullException>(() => cat.DetermineEncounterWith(null!));
    }

    [Fact]
    public void ProposeAndAcceptRendezvous_UpdatesRendezvousStateAndInitiatesMovement()
    {
        var now = DateTimeOffset.UtcNow;
        var partnerId = Guid.NewGuid();
        var meetingPoint = new Position(5, 5);

        var proposer = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), now);
        proposer.ProposeRendezvous(partnerId, meetingPoint, CatActionType.Lick, 2.0, now);

        Assert.Equal(RendezvousState.MovingToMeetingPoint, proposer.RendezvousState);
        Assert.Equal(partnerId, proposer.EngagedWithCatId);
        Assert.Equal(meetingPoint, proposer.RendezvousPoint);
        Assert.Equal(CatActionType.Walk, proposer.CurrentAction);
        Assert.Equal(meetingPoint, proposer.Movement.TargetPosition);

        var accepter = CatAgent.Create(partnerId, CatCharacter.Friendly, CatCoefficients.Default, new Position(10, 10), now);
        accepter.AcceptRendezvous(proposer.Id, meetingPoint, CatActionType.Lick, 1.5, now);

        Assert.Equal(RendezvousState.MovingToMeetingPoint, accepter.RendezvousState);
        Assert.Equal(proposer.Id, accepter.EngagedWithCatId);
        Assert.Equal(meetingPoint, accepter.RendezvousPoint);
        Assert.Equal(CatActionType.Walk, accepter.CurrentAction);
    }

    [Fact]
    public void ProposeRendezvous_WithEmptyOrSelfId_ThrowsArgumentException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentException>(() =>
            cat.ProposeRendezvous(Guid.Empty, new Position(5, 5), CatActionType.Lick, 2.0, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() =>
            cat.ProposeRendezvous(cat.Id, new Position(5, 5), CatActionType.Lick, 2.0, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void StartEngagement_Fight_HaltsMovementTransitionsToInEngagementAndEmitsFightDamage()
    {
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(0, 0), now);
        cat.StartWalking(new Position(10, 0), 3.0, now);
        cat.ClearDomainEvents();

        var fightTime = now.AddSeconds(1.0);
        var fightDuration = TimeSpan.FromSeconds(4.0);
        cat.StartEngagement(CatActionType.Fight, fightTime, fightDuration, partnerId);

        Assert.Equal(RendezvousState.InEngagement, cat.RendezvousState);
        Assert.Equal(CatActionType.Fight, cat.CurrentAction);
        Assert.Equal(partnerId, cat.EngagedWithCatId);
        Assert.Equal(0.0, cat.Movement.Speed);
        Assert.Equal(3, cat.MovementVersion);
        Assert.Equal(fightTime, cat.ActionStartedAt);
        Assert.Equal(fightTime + fightDuration, cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatMovementUpdatedDomainEvent);
        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Walk);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Fight && started.TargetCatId == partnerId);

        var vitalsEffect = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single();
        Assert.Equal("FightDamage", vitalsEffect.Reason);
        Assert.InRange(vitalsEffect.DeltaHealth, -25.0, -10.0);
        Assert.Equal(5.0, vitalsEffect.DeltaHunger);
        Assert.Equal(-10.0, vitalsEffect.DeltaHappiness);
    }

    [Fact]
    public void StartEngagement_Lick_EmitsLickingBoostVitalsEffect()
    {
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, new CatCoefficients(1.3, 1.0, 1.0), new Position(5, 5), now);
        cat.ClearDomainEvents();

        var lickDuration = TimeSpan.FromSeconds(5.0);
        cat.StartEngagement(CatActionType.Lick, now, lickDuration, partnerId);

        Assert.Equal(RendezvousState.InEngagement, cat.RendezvousState);
        Assert.Equal(CatActionType.Lick, cat.CurrentAction);

        var vitalsEffect = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single();
        Assert.Equal("LickingBoost", vitalsEffect.Reason);
        Assert.Equal(0.0, vitalsEffect.DeltaHealth);
        Assert.Equal(0.0, vitalsEffect.DeltaHunger);
        Assert.Equal(10.0 * 1.3, vitalsEffect.DeltaHappiness, precision: 2);
    }

    [Fact]
    public void StartEngagement_WithInvalidActionOrDuration_ThrowsException()
    {
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        Assert.Throws<ArgumentException>(() =>
            cat.StartEngagement(CatActionType.Stand, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(3)));
        Assert.Throws<ArgumentException>(() =>
            cat.StartEngagement(CatActionType.Eat, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(3)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cat.StartEngagement(CatActionType.Fight, DateTimeOffset.UtcNow, TimeSpan.Zero));
    }

    [Fact]
    public void CompleteEngagement_TransitionsBackToStandAndClearsRendezvous()
    {
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), now);
        cat.StartEngagement(CatActionType.Lick, now, TimeSpan.FromSeconds(5.0), partnerId);
        cat.ClearDomainEvents();

        var completeTime = now.AddSeconds(5.0);
        cat.CompleteEngagement(completeTime);

        Assert.Equal(RendezvousState.None, cat.RendezvousState);
        Assert.Null(cat.EngagedWithCatId);
        Assert.Null(cat.RendezvousPoint);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
        Assert.Equal(completeTime, cat.ActionStartedAt);
        Assert.NotNull(cat.ActionExpiresAt);

        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Lick);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void CancelEngagement_ClearsRendezvousAndHalts()
    {
        var now = DateTimeOffset.UtcNow;
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), now);
        cat.ProposeRendezvous(partnerId, new Position(5, 5), CatActionType.Lick, 2.0, now);
        cat.ClearDomainEvents();

        cat.CancelEngagement(now.AddSeconds(1));

        Assert.Equal(RendezvousState.None, cat.RendezvousState);
        Assert.Null(cat.EngagedWithCatId);
        Assert.Null(cat.RendezvousPoint);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);
    }

    [Fact]
    public void Tick_WhenEngagementExpires_AutomaticallyCompletesEngagement()
    {
        var now = new DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero);
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), now);
        var duration = TimeSpan.FromSeconds(4.0);
        cat.StartEngagement(CatActionType.Fight, now, duration, partnerId);
        cat.ClearDomainEvents();

        var tickTime = now + duration;
        cat.Tick(tickTime);

        Assert.Equal(RendezvousState.None, cat.RendezvousState);
        Assert.Equal(CatActionType.Stand, cat.CurrentAction);

        Assert.Contains(cat.DomainEvents, e => e is CatActionEndedDomainEvent ended && ended.Action == CatActionType.Fight);
        Assert.Contains(cat.DomainEvents, e => e is CatActionStartedDomainEvent started && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void StartEngagement_Fight_EmitsMatchingActionIdInActionStartedAndVitalsEffectEvents()
    {
        var now = DateTimeOffset.UtcNow;
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5, 5), now);
        var duration = TimeSpan.FromSeconds(5.0);

        cat.StartEngagement(CatActionType.Fight, now, duration, partnerId);

        var actionStarted = cat.DomainEvents.OfType<CatActionStartedDomainEvent>().Single(e => e.Action == CatActionType.Fight);
        var vitalsEffect = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single(e => e.Reason == "FightDamage");

        Assert.NotEqual(Guid.Empty, cat.CurrentActionId);
        Assert.Equal(cat.CurrentActionId, actionStarted.ActionId);
        Assert.Equal(cat.CurrentActionId, vitalsEffect.ActionId);
    }

    [Fact]
    public void StartEngagement_WithFixedCombatDamageSettings_InflictsSpecifiedFixedDamage()
    {
        var now = DateTimeOffset.UtcNow;
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(0, 0), now);
        var settings = CombatDamageSettings.CreateFixed(25.0);

        cat.StartEngagement(CatActionType.Fight, now, TimeSpan.FromSeconds(3), partnerId, damageSettings: settings);

        var vitals = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single(e => e.Reason == "FightDamage");
        Assert.Equal(-25.0, vitals.DeltaHealth);
    }

    [Fact]
    public void StartEngagement_WithRandomCombatDamageSettings_InflictsDamageInRange()
    {
        var now = DateTimeOffset.UtcNow;
        var partnerId = Guid.NewGuid();
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(0, 0), now);
        var settings = CombatDamageSettings.CreateRandom(5.0, 30.0);

        cat.StartEngagement(CatActionType.Fight, now, TimeSpan.FromSeconds(3), partnerId, damageSettings: settings);

        var vitals = cat.DomainEvents.OfType<CatVitalsEffectDomainEvent>().Single(e => e.Reason == "FightDamage");
        Assert.InRange(vitals.DeltaHealth, -30.0, -5.0);
    }

    [Fact]
    public void Tick_WhenStandingAndActionExpiresWithDefaultMultiplier_StartsWalkingWithBaseSpeed()
    {
        var now = DateTimeOffset.UtcNow;
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5, 5), now);
        var tickTime = now.AddSeconds(15.0);

        cat.Tick(tickTime, new RoomBounds(0, 100, 0, 100), speedMultiplier: 1.0);

        Assert.Equal(CatActionType.Walk, cat.CurrentAction);
        Assert.InRange(cat.Movement.Speed, 1.2, 1.8);
    }

    [Fact]
    public void Tick_WhenStandingAndActionExpiresWithMultiplier_StartsWalkingWithAcceleratedSpeed()
    {
        var now = DateTimeOffset.UtcNow;
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5, 5), now);
        var tickTime = now.AddSeconds(15.0);

        cat.Tick(tickTime, new RoomBounds(0, 100, 0, 100), speedMultiplier: 3.0);

        Assert.Equal(CatActionType.Walk, cat.CurrentAction);
        Assert.InRange(cat.Movement.Speed, 1.2 * 3.0, 1.8 * 3.0);
    }
}
