namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatStateSnapshot
{
    public int Satiety { get; }
    public int Happiness { get; }
    public int Health { get; }
    public int Energy { get; }
    public DateTimeOffset DeathTime { get; }

    public CatStateSnapshot(int satiety, int happiness, int health, int energy, DateTimeOffset deathTime)
    {
        Satiety = Math.Clamp(satiety, 0, 100);
        Happiness = Math.Clamp(happiness, 0, 100);
        Health = Math.Clamp(health, 0, 100);
        Energy = Math.Clamp(energy, 0, 100);
        DeathTime = deathTime;
    }

    public static CatStateSnapshot Initial(DateTimeOffset estimatedDeathTime) =>
        new(satiety: 100, happiness: 100, health: 100, energy: 100, deathTime: estimatedDeathTime);
}

