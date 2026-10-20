using CatCafe.Server.Domain.Enums;

namespace CatCafe.Server.Domain.ValueObjects;

public class CatCharacter
{
    public Temperament Temperament { get; set; }
    
    public double SatietyCoefficient { get; set; }
    public double HappinessCoefficient { get; set; }
    public double TactilityCoefficient { get; set; }
    public double EnergyCoefficient { get; set; }
}
