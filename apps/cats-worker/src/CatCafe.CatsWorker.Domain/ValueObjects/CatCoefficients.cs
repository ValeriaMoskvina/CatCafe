namespace CatCafe.CatsWorker.Domain.ValueObjects;

public readonly record struct CatCoefficients(
    double Tactility,
    double Happiness,
    double Satiety
)
{
    public static CatCoefficients Default => new(1.0, 1.0, 1.0);
}
