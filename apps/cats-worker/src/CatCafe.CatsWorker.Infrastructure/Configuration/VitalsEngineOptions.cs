namespace CatCafe.CatsWorker.Infrastructure.Configuration;

/// <summary>
/// Настройки скоростей деградации показателей жизнедеятельности кошек.
/// </summary>
public sealed class VitalsEngineOptions
{
    public const string SectionName = "VitalsEngine";

    /// <summary>
    /// Скорость естественного роста голода (в процентах в минуту).
    /// </summary>
    public double HungerIncreasePerMinute { get; init; } = 2.0;

    /// <summary>
    /// Скорость естественного падения счастья без внимания (в процентах в минуту).
    /// </summary>
    public double HappinessDecreasePerMinute { get; init; } = 1.5;

    /// <summary>
    /// Скорость потери здоровья в минуту при голоде = 100% или счастье = 0%.
    /// </summary>
    public double HealthDamagePerMinute { get; init; } = 5.0;
}
