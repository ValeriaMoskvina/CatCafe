namespace CatCafe.CatsWorker.Domain.ValueObjects;

/// <summary>
/// Снимок текущего физиологического состояния кота.
/// </summary>
public readonly record struct VitalsSnapshot(
    double Health,
    double Hunger,
    double Happiness,
    bool IsAlive
);
