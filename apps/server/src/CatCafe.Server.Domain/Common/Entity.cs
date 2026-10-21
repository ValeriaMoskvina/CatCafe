namespace CatCafe.Server.Domain.Common;

public abstract class Entity<TId> : IEntity<TId>
{
    public TId Id { get; protected set; }

    protected Entity(TId id)
    {
        Id = id;
    }
}
