namespace CatCafe.Server.Application.Configuration;

public class FeatureFlagsOptions
{
    public const string SectionName = "FeatureManagement";

    public bool IncreasedCatLimit { get; init; }
    public int IncreasedMaxCatsPerUser { get; init; } = 10;
}
