namespace CatCafeAPI.Domain.Entities;

public enum CatActionType
{
    Stand,
    Sit,
    Walk,
    Sleep,
    Eat,  //хз,так то feed это действие производимое над котом. Надо ли его внутрь действий кота запихивать
    BeingPetted, //аналогично
    Fight,
    Cuddle
}