namespace CatCafe.CatsWorker.Infrastructure.Configuration;

public sealed class VitalsEngineOptions
{
    public const string SectionName = "VitalsEngine";

    public double HungerIncreasePerMinute { get; init; } = 2.0;
    public double HappinessDecreasePerMinute { get; init; } = 1.5;
    public double HealthDamagePerMinute { get; init; } = 5.0;
}
