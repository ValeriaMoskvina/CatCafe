namespace CatCafe.CatsBrain.Domain.Enums;

/// <summary>
/// Тип текущего действия / состояния кота в пространственной симуляции.
/// </summary>
public enum CatActionType
{
    Standing = 0,
    Walking = 1,
    Sleeping = 2,
    Eating = 3,
    BeingPetted = 4,
    Fighting = 5,
    Cuddling = 6
}
