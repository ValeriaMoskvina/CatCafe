namespace CatCafeAPI;


public class Cat: IEntity 
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    
}