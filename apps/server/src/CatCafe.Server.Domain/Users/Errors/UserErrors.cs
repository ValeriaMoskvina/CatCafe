using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Domain.Users.Errors;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("User.NotFound", "Пользователь не найден.");
    public static readonly Error EmailAlreadyExists = Error.Conflict("User.EmailAlreadyExists", "Пользователь с таким email уже зарегистрирован.");
    public static readonly Error InvalidCredentials = Error.Unauthorized("User.InvalidCredentials", "Неверный email или пароль.");
    public static readonly Error CatLimitExceeded = Error.Conflict("User.CatLimitExceeded", "Достигнут максимальный лимит в 3 кошки на пользователя.");
    public static readonly Error EmptyUserName = Error.Validation("User.EmptyUserName", "Имя пользователя не может быть пустым.");
    public static readonly Error EmptyEmail = Error.Validation("User.EmptyEmail", "Email не может быть пустым.");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("User.InvalidRefreshToken", "Недействительный refresh token.");
    public static readonly Error ExpiredRefreshToken = Error.Unauthorized("User.ExpiredRefreshToken", "Срок действия refresh token истек.");
    public static readonly Error RefreshTokenReused = Error.Unauthorized("User.RefreshTokenReused", "Обнаружена попытка повторного использования токена. Сессия аннулирована в целях безопасности.");
}
