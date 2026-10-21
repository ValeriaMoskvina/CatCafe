namespace CatCafe.Server.Domain.Common;

public interface IEntity<TId>
{
    TId Id { get; }
}

