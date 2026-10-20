using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Domain.Users.Errors;

public static class UserErrors
{
    public static readonly Error CatLimitExceeded = new("User.CatLimitExceeded", "User has reached the maximum allowed limit of 3 cats.");
    public static readonly Error EmptyUserName = new("User.EmptyUserName", "UserName cannot be empty.");
    public static readonly Error EmptyEmail = new("User.EmptyEmail", "Email cannot be empty.");
}

