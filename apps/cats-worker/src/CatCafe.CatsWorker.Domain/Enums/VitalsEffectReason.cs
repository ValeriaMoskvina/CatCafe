namespace CatCafe.CatsWorker.Domain.Enums;

/// <summary>
/// Причина изменения витальных показателей кота.
/// </summary>
public enum VitalsEffectReason
{
    PlayerPet = 0,
    EatingFood = 1,
    LickingBoost = 2,
    FightDamage = 3
}
