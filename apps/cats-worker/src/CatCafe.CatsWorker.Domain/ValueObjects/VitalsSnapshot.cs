namespace CatCafe.CatsWorker.Domain.ValueObjects;

public readonly record struct VitalsSnapshot(
    double Health,
    double Hunger,
    double Happiness,
    bool IsAlive
);
