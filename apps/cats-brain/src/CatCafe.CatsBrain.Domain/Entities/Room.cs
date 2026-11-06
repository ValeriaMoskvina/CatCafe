using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

public class Room
{
    private readonly Dictionary<Guid, CatAgent> _cats = [];

    public Guid Id { get; private set; }
    public RoomBounds Bounds { get; private set; }

    public IReadOnlyCollection<CatAgent> Cats => _cats.Values;

    protected Room()
    {
    }

    public static Room Create(Guid id, RoomBounds? bounds = null)
    {
        throw new NotImplementedException();
    }

    public void AddCat(CatAgent cat)
    {
        throw new NotImplementedException();
    }

    public bool RemoveCat(Guid catId)
    {
        return _cats.Remove(catId);
    }

    public bool TryGetCat(Guid catId, out CatAgent? cat)
    {
        return _cats.TryGetValue(catId, out cat);
    }

    public void PetCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        throw new NotImplementedException();
    }

    public void FeedCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        throw new NotImplementedException();
    }

    public void CheckEncounters(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void Tick(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<IDomainEvent> CollectAndClearDomainEvents()
    {
        throw new NotImplementedException();
    }
}
