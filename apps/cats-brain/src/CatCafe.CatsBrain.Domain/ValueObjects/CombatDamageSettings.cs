namespace CatCafe.CatsBrain.Domain.ValueObjects;

public readonly record struct CombatDamageSettings
{
    public bool IsRandomDamage { get; }
    public double FixedDamage { get; }
    public double MinDamage { get; }
    public double MaxDamage { get; }

    public CombatDamageSettings(
        bool isRandomDamage = false,
        double fixedDamage = 20.0,
        double minDamage = 5.0,
        double maxDamage = 30.0)
    {
        IsRandomDamage = isRandomDamage;
        FixedDamage = fixedDamage > 0.0 ? fixedDamage : 20.0;
        MinDamage = minDamage >= 0.0 ? minDamage : 5.0;
        MaxDamage = maxDamage >= MinDamage ? maxDamage : 30.0;
    }

    public static CombatDamageSettings CreateFixed(double fixedDamage = 20.0) => new(false, fixedDamage);

    public static CombatDamageSettings CreateRandom(double minDamage = 5.0, double maxDamage = 30.0) => new(true, 20.0, minDamage, maxDamage);

    public double CalculateDamage(Random? random = null)
    {
        if (!IsRandomDamage)
        {
            return FixedDamage > 0.0 ? FixedDamage : 20.0;
        }

        var rng = random ?? Random.Shared;
        var min = (int)Math.Round(MinDamage);
        var max = (int)Math.Round(MaxDamage);
        return (double)rng.Next(min, max + 1);
    }
}
