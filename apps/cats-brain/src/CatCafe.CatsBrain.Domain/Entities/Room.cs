using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

public class Room
{
    private const double EncounterDistanceThreshold = 2.0;

    private readonly Dictionary<Guid, CatAgent> _cats = [];
    private readonly List<IDomainEvent> _pendingDomainEvents = [];

    private Room()
    {
    }

    public Guid Id { get; private set; }
    public RoomBounds Bounds { get; private set; }

    public IReadOnlyCollection<CatAgent> Cats => _cats.Values;

    public static Room Create(Guid id, RoomBounds? bounds = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Room ID cannot be empty.", nameof(id));
        }

        return new Room
        {
            Id = id,
            Bounds = bounds ?? RoomBounds.Default
        };
    }

    public void AddCat(CatAgent cat)
    {
        ArgumentNullException.ThrowIfNull(cat);

        if (!_cats.TryAdd(cat.Id, cat))
        {
            throw new InvalidOperationException($"Cat with ID '{cat.Id}' already exists in room.");
        }
    }

    public bool RemoveCat(Guid catId)
    {
        if (_cats.Remove(catId, out var removedCat))
        {
            var now = DateTimeOffset.UtcNow;
            var partnerId = removedCat.EngagedWithCatId;

            if (removedCat.CurrentAction != CatActionType.Stand)
            {
                removedCat.CancelEngagement(now);
            }

            if (removedCat.DomainEvents.Count > 0)
            {
                _pendingDomainEvents.AddRange(removedCat.DomainEvents);
                removedCat.ClearDomainEvents();
            }

            if (partnerId.HasValue &&
                _cats.TryGetValue(partnerId.Value, out var partner))
            {
                partner.CancelEngagement(now);
            }

            return true;
        }

        return false;
    }

    public bool TryGetCat(Guid catId, out CatAgent? cat)
    {
        return _cats.TryGetValue(catId, out cat);
    }

    public void PetCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        if (_cats.TryGetValue(catId, out var cat))
        {
            cat.Pet(now, duration);
        }
    }

    public void FeedCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        if (_cats.TryGetValue(catId, out var cat))
        {
            cat.Feed(now, duration);
        }
    }

    public void CheckEncounters(DateTimeOffset now, CombatDamageSettings damageSettings = default)
    {
        var eligibleCats = _cats.Values
            .Where(c => c.RendezvousState == RendezvousState.None &&
                        c.CanEncounter(now) &&
                        (c.CurrentAction == CatActionType.Stand || c.CurrentAction == CatActionType.Walk))
            .ToList();

        var engagedIds = new HashSet<Guid>();

        for (var i = 0; i < eligibleCats.Count; i++)
        {
            var catA = eligibleCats[i];
            if (engagedIds.Contains(catA.Id))
            {
                continue;
            }

            var posA = catA.Movement.CalculateCurrentPosition(now);

            for (var j = i + 1; j < eligibleCats.Count; j++)
            {
                var catB = eligibleCats[j];
                if (engagedIds.Contains(catB.Id))
                {
                    continue;
                }

                var posB = catB.Movement.CalculateCurrentPosition(now);
                if (posA.DistanceTo(posB) <= EncounterDistanceThreshold)
                {
                    var (action, duration) = CatAgent.ResolveEncounter(catA.Character, catB.Character);

                    catA.StartEngagement(action, now, duration, catB.Id, random: null, damageSettings);
                    catB.StartEngagement(action, now, duration, catA.Id, random: null, damageSettings);

                    engagedIds.Add(catA.Id);
                    engagedIds.Add(catB.Id);
                    break;
                }
            }
        }
    }

    public void Tick(DateTimeOffset now, double speedMultiplier = 1.0)
    {
        foreach (var cat in _cats.Values)
        {
            if (cat.CurrentAction == CatActionType.Fight || cat.CurrentAction == CatActionType.Lick)
            {
                if (cat.ActionExpiresAt.HasValue && now >= cat.ActionExpiresAt.Value)
                {
                    var partnerId = cat.EngagedWithCatId;
                    cat.CompleteEngagement(now);
                    if (partnerId.HasValue && _cats.TryGetValue(partnerId.Value, out var partner))
                    {
                        if (partner.CurrentAction == CatActionType.Fight || partner.CurrentAction == CatActionType.Lick)
                        {
                            partner.CompleteEngagement(now);
                        }
                    }
                    continue;
                }
            }

            cat.Tick(now, Bounds, speedMultiplier);
        }
    }

    public IReadOnlyList<IDomainEvent> CollectAndClearDomainEvents()
    {
        var events = new List<IDomainEvent>(_pendingDomainEvents);
        _pendingDomainEvents.Clear();

        foreach (var cat in _cats.Values)
        {
            if (cat.DomainEvents.Count > 0)
            {
                events.AddRange(cat.DomainEvents);
                cat.ClearDomainEvents();
            }
        }

        return events.AsReadOnly();
    }
}
