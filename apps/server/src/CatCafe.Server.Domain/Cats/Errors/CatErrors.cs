using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Domain.Cats.Errors;

public static class CatErrors
{
    public static readonly Error NotFound = Error.NotFound("Cat.NotFound", "Кошка с указанным идентификатором не найдена.");
    public static readonly Error NotOwner = Error.Forbidden("Cat.NotOwner", "Пользователь не является владельцем этой кошки.");
    public static readonly Error AlreadyDead = Error.Validation("Cat.AlreadyDead", "Невозможно взаимодействовать с умершей кошкой.");
    public static readonly Error AlreadyFed = Error.Validation("Cat.AlreadyFed", "Кошка уже сыта.");
    public static readonly Error EmptyName = Error.Validation("Cat.EmptyName", "Имя кошки не может быть пустым.");
    public static readonly Error InvalidOwner = Error.Validation("Cat.InvalidOwner", "Идентификатор владельца не может быть пустым.");
    public static readonly Error InteractionCooldown = Error.TooManyRequests("Cat.InteractionCooldown", "Подождите несколько секунд перед следующим действием с кошкой.");
}
