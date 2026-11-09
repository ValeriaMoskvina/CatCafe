using CatCafe.CatsBrain.Domain.Entities;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using Xunit;

namespace CatCafe.CatsBrain.UnitTests;

public class RoomTests
{
    [Fact]
    public void Create_WithValidId_InitializesCorrectState()
    {
        var id = Guid.NewGuid();

        var room = Room.Create(id);

        Assert.Equal(id, room.Id);
        Assert.Equal(RoomBounds.Default, room.Bounds);
        Assert.Empty(room.Cats);
    }

    [Fact]
    public void Create_WithCustomBounds_StoresBounds()
    {
        var id = Guid.NewGuid();
        var bounds = new RoomBounds(0, 50, 0, 50);

        var room = Room.Create(id, bounds);

        Assert.Equal(bounds, room.Bounds);
    }

    [Fact]
    public void Create_WithEmptyId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Room.Create(Guid.Empty));
    }

    [Fact]
    public void AddCat_AddsCatToRoom()
    {
        var room = Room.Create(Guid.NewGuid());
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);

        room.AddCat(cat);

        Assert.Single(room.Cats);
        Assert.True(room.TryGetCat(cat.Id, out var retrieved));
        Assert.Same(cat, retrieved);
    }

    [Fact]
    public void AddCat_DuplicateId_ThrowsInvalidOperationException()
    {
        var room = Room.Create(Guid.NewGuid());
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default);
        room.AddCat(cat);

        Assert.Throws<InvalidOperationException>(() => room.AddCat(cat));
    }

    [Fact]
    public void RemoveCat_RemovesCatAndCancelsPartnerEngagement()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5, 5), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5.5, 5.5), now);

        room.AddCat(catA);
        room.AddCat(catB);

        room.CheckEncounters(now);
        Assert.Equal(RendezvousState.InEngagement, catA.RendezvousState);
        Assert.Equal(RendezvousState.InEngagement, catB.RendezvousState);

        var removed = room.RemoveCat(catA.Id);

        Assert.True(removed);
        Assert.False(room.TryGetCat(catA.Id, out _));
        Assert.Equal(RendezvousState.None, catB.RendezvousState);
        Assert.Equal(CatActionType.Stand, catB.CurrentAction);
    }

    [Fact]
    public void PetCat_And_FeedCat_TriggerActionsOnTargetCat()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());
        var cat = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), now);
        room.AddCat(cat);

        room.PetCat(cat.Id, now, TimeSpan.FromSeconds(3));
        Assert.Equal(CatActionType.Pet, cat.CurrentAction);

        var next = now.AddSeconds(4);
        room.FeedCat(cat.Id, next, TimeSpan.FromSeconds(5));
        Assert.Equal(CatActionType.Eat, cat.CurrentAction);
    }

    [Fact]
    public void CheckEncounters_WhenDistanceWithinTwoMeters_StartsEngagementOnBoth()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5.0, 5.0), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(6.2, 5.0), now);

        room.AddCat(catA);
        room.AddCat(catB);

        room.CheckEncounters(now);

        Assert.Equal(RendezvousState.InEngagement, catA.RendezvousState);
        Assert.Equal(RendezvousState.InEngagement, catB.RendezvousState);
        Assert.Equal(CatActionType.Fight, catA.CurrentAction);
        Assert.Equal(CatActionType.Fight, catB.CurrentAction);
        Assert.Equal(catB.Id, catA.EngagedWithCatId);
        Assert.Equal(catA.Id, catB.EngagedWithCatId);
    }

    [Fact]
    public void CheckEncounters_WhenDistanceGreaterThanTwoMeters_DoesNotTrigger()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(0.0, 0.0), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5.0, 5.0), now);

        room.AddCat(catA);
        room.AddCat(catB);

        room.CheckEncounters(now);

        Assert.Equal(RendezvousState.None, catA.RendezvousState);
        Assert.Equal(RendezvousState.None, catB.RendezvousState);
    }

    [Fact]
    public void CheckEncounters_WhenCatAlreadyBusy_SkipsEncounter()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5.0, 5.0), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5.5, 5.0), now);

        room.AddCat(catA);
        room.AddCat(catB);

        room.PetCat(catA.Id, now, TimeSpan.FromSeconds(3));

        room.CheckEncounters(now);

        Assert.Equal(CatActionType.Pet, catA.CurrentAction);
        Assert.Equal(RendezvousState.None, catA.RendezvousState);
        Assert.Equal(RendezvousState.None, catB.RendezvousState);
    }

    [Fact]
    public void Tick_AdvancesSimulationForAllCats()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid(), new RoomBounds(0, 10, 0, 10));

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 5), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(2, 2), now);

        room.AddCat(catA);
        room.AddCat(catB);

        room.Tick(now);

        Assert.Equal(CatActionType.Walk, catA.CurrentAction);
        Assert.Equal(CatActionType.Walk, catB.CurrentAction);
    }

    [Fact]
    public void CollectAndClearDomainEvents_CollectsAllEventsAndClearsAgents()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(0, 0), now);
        catA.StartWalking(new Position(10, 0), 2.0, now);
        room.AddCat(catA);

        var events = room.CollectAndClearDomainEvents();

        Assert.NotEmpty(events);
        Assert.Empty(catA.DomainEvents);

        var secondCallEvents = room.CollectAndClearDomainEvents();
        Assert.Empty(secondCallEvents);
    }

    [Fact]
    public void RemoveCat_WhenFighting_CollectsEndedEventsForBothCatsAndPartnerReturnsToStand()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5, 5), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Normal, CatCoefficients.Default, new Position(5, 6), now);

        room.AddCat(catA);
        room.AddCat(catB);
        room.CheckEncounters(now);
        room.CollectAndClearDomainEvents();

        Assert.Equal(CatActionType.Fight, catA.CurrentAction);
        Assert.Equal(CatActionType.Fight, catB.CurrentAction);

        var removed = room.RemoveCat(catA.Id);

        Assert.True(removed);
        Assert.Equal(CatActionType.Stand, catB.CurrentAction);
        Assert.Equal(RendezvousState.None, catB.RendezvousState);

        var events = room.CollectAndClearDomainEvents();

        Assert.Contains(events, e => e is CatCafe.CatsBrain.Domain.Events.CatActionEndedDomainEvent ended && ended.CatId == catA.Id && ended.Action == CatActionType.Fight);
        Assert.Contains(events, e => e is CatCafe.CatsBrain.Domain.Events.CatActionEndedDomainEvent ended && ended.CatId == catB.Id && ended.Action == CatActionType.Fight);
        Assert.Contains(events, e => e is CatCafe.CatsBrain.Domain.Events.CatActionStartedDomainEvent started && started.CatId == catB.Id && started.Action == CatActionType.Stand);
    }

    [Fact]
    public void RemoveCat_WhenBothFightingCatsDie_CollectsEndedEventsForBoth()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5, 5), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Aggressive, CatCoefficients.Default, new Position(5, 6), now);

        room.AddCat(catA);
        room.AddCat(catB);
        room.CheckEncounters(now);
        room.CollectAndClearDomainEvents();

        room.RemoveCat(catA.Id);
        room.RemoveCat(catB.Id);

        var events = room.CollectAndClearDomainEvents();

        Assert.Contains(events, e => e is CatCafe.CatsBrain.Domain.Events.CatActionEndedDomainEvent ended && ended.CatId == catA.Id && ended.Action == CatActionType.Fight);
        Assert.Contains(events, e => e is CatCafe.CatsBrain.Domain.Events.CatActionEndedDomainEvent ended && ended.CatId == catB.Id && ended.Action == CatActionType.Fight);
    }

    [Fact]
    public void CheckEncounters_AfterLickingCompletes_DoesNotImmediatelyReEnterLickingDueToCooldown()
    {
        var now = DateTimeOffset.UtcNow;
        var room = Room.Create(Guid.NewGuid());

        var catA = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5, 5), now);
        var catB = CatAgent.Create(Guid.NewGuid(), CatCharacter.Friendly, CatCoefficients.Default, new Position(5, 6), now);

        room.AddCat(catA);
        room.AddCat(catB);
        room.CheckEncounters(now);

        Assert.Equal(CatActionType.Lick, catA.CurrentAction);
        Assert.Equal(CatActionType.Lick, catB.CurrentAction);

        var expireTime = catA.ActionExpiresAt!.Value.AddMilliseconds(100);
        room.Tick(expireTime);

        Assert.Equal(CatActionType.Stand, catA.CurrentAction);
        Assert.Equal(CatActionType.Stand, catB.CurrentAction);
        Assert.Equal(RendezvousState.None, catA.RendezvousState);
        Assert.Equal(RendezvousState.None, catB.RendezvousState);

        room.CheckEncounters(expireTime);

        Assert.Equal(CatActionType.Stand, catA.CurrentAction);
        Assert.Equal(CatActionType.Stand, catB.CurrentAction);
        Assert.Equal(RendezvousState.None, catA.RendezvousState);
        Assert.Equal(RendezvousState.None, catB.RendezvousState);
    }
}
