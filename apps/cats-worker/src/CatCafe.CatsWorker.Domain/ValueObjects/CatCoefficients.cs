namespace CatCafe.CatsWorker.Domain.ValueObjects;

/// <summary>
/// Физиологические коэффициенты кота:
/// - Tactility: восприимчивость к поглаживаниям.
/// - Happiness: базовая скорость изменения настроения и устойчивость к тоске.
/// - Satiety: скорость метаболизма (насколько долго кот остается сытым).
/// </summary>
public readonly record struct CatCoefficients(
    double Tactility,
    double Happiness,
    double Satiety
)
{
    public static CatCoefficients Default => new(1.0, 1.0, 1.0);
}
