using CatCafeAPI.Domain.Enums;

namespace CatCafeAPI;

public class CatCharacter
{
    public Temperament Temperament { get; set; }
    
    //предпочтения кота (не мвп, поэтому можем ограничиться только темпераментом)
    public double SatietyCoefficient { get; set; }
    public double HappinessCoefficient { get; set; }
    public double TactilityCoefficient { get; set; }
    public double EnergyCoefficient { get; set; }
}