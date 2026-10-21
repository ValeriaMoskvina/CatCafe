using CatCafe.Server.Domain.Cats.Enums;

namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatCharacter(
    Temperament Temperament,
    double SatietyCoefficient,
    double HappinessCoefficient,
    double TactilityCoefficient,
    double EnergyCoefficient
)
{
    public static CatCharacter Default() => new(
        Temperament.Normal,
        SatietyCoefficient: 1.0,
        HappinessCoefficient: 1.0,
        TactilityCoefficient: 1.0,
        EnergyCoefficient: 1.0
    );
}
