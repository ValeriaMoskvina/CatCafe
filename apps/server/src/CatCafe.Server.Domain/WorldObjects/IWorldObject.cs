using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.WorldObjects;

public interface IWorldObject : IEntity<Guid>
{
    Position Position { get; }
}
