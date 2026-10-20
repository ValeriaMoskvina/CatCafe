namespace CatCafe.Server.Domain.Entities;

public class Map : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    
    public int Height { get; set; }
    public int Width { get; set; }
}
