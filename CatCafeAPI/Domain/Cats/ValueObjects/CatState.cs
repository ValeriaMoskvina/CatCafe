using CatCafeAPI.Domain.ValueObjects;

namespace CatCafeAPI;

//мне тут нейронка предложла это рекордом сделать. 
public class CatState
{
    public int Satiety { get; set; }
    public int Happiness { get; set; }
    public int Health { get; set; } 
    public int Energy { get; set; }
    public DateTimeOffset DeathTime { get; private set; }
}