using CatCafe.Server.Domain.Enums;
using CatCafe.Server.Domain.ValueObjects;

namespace CatCafe.Server.Domain.Entities;

public class Cat : IEntity 
{
    public Guid Id { get; set; }
    Guid OwnerId { get; set; }
    
    public string Name { get; set; }
    public readonly DateTimeOffset Birthday;
    CoatColor Color { get; set; }
    CatBreed Breed { get; set; }
    CatCharacter CatCharacter { get; set; }
    
    CatState State { get; set; }
    public Position CurrentPosition { get; set; }
    public CatActionType? CurrentAction { get; set; }
}
