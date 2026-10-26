namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatStateSnapshot
{
    public int Health { get; }
    public int Hunger { get; }
    public int Happiness { get; }
    public DateTimeOffset DeathTime { get; }

    public CatStateSnapshot(int health, int hunger, int happiness, DateTimeOffset deathTime = default)
    {
        Health = Math.Clamp(health, 0, 100);
        Hunger = Math.Clamp(hunger, 0, 100);
        Happiness = Math.Clamp(happiness, 0, 100);
        DeathTime = deathTime;
    }

    public static CatStateSnapshot Initial() =>
        new(health: 100, hunger: 0, happiness: 100, deathTime: default);
}
