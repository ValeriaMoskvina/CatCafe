namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatCoefficients(
    float Tactility,
    float Happiness,
    float Satiety
)
{
    public static CatCoefficients Default() => new(Tactility: 1.0f, Happiness: 1.0f, Satiety: 1.0f);
}

