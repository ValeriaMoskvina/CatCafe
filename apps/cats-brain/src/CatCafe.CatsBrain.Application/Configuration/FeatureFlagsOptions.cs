namespace CatCafe.CatsBrain.Application.Configuration;

public class FeatureFlagsOptions
{
    public const string SectionName = "FeatureManagement";

    public bool RandomFightDamage { get; init; }
    public bool FastCatSpeed { get; init; }
    public double FastCatSpeedMultiplier { get; init; } = 2.0;
}
