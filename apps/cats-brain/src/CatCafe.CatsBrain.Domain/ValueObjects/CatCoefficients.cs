namespace CatCafe.CatsBrain.Domain.ValueObjects;

/// <summary>
/// Физиологические коэффициенты кота:
/// - Tactility: коэффициент тактильности (восприимчивость к поглаживаниям).
/// - Happiness: коэффициент радости (устойчивость настроения).
/// - Satiety: коэффициент сытости (скорость метаболизма).
/// </summary>
public readonly record struct CatCoefficients(
    double Tactility,
    double Happiness,
    double Satiety
)
{
    public static CatCoefficients Default => new(1.0, 1.0, 1.0);
}
