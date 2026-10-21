using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Domain.Cats.Errors;

public static class CatErrors
{
    public static readonly Error NotOwner = new("Cat.NotOwner", "User is not authorized to interact with this cat.");
    public static readonly Error AlreadyDead = new("Cat.AlreadyDead", "Cannot interact with a deceased cat.");
    public static readonly Error EmptyName = new("Cat.EmptyName", "Cat name cannot be empty.");
    public static readonly Error InvalidOwner = new("Cat.InvalidOwner", "Owner ID cannot be empty.");
}

