namespace CatCafe.CatsBrain.Domain.Enums;

/// <summary>
/// Тип текущего действия / состояния кота в симуляции кафе.
/// Примечание: состояние сна исключено (коты не спят).
/// </summary>
public enum CatActionType
{
    Stand = 0,
    Walk = 1,
    Eat = 2,
    Pet = 3,
    Lick = 4,
    Fight = 5
}
