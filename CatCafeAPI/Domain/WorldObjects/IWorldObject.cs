using CatCafeAPI.Domain.ValueObjects;

namespace CatCafeAPI.Domain.WorldObjects;

public interface IWorldObject
{
    Guid Id { get; set; }
    Position Position { get; set; }
}