using CatCafe.Server.Domain.ValueObjects;

namespace CatCafe.Server.Domain.WorldObjects;

public interface IWorldObject
{
    Guid Id { get; set; }
    Position Position { get; set; }
}
