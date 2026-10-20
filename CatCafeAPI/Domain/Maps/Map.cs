namespace CatCafeAPI.Domain.Entities;

public class Map: IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    
    public int Height { get; set; }
    public int Width { get; set; }
    
    //public int[] Cats { get; set; }
    //public int[] MapObjects { get; set; }
}