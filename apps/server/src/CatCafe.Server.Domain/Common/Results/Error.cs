namespace CatCafe.Server.Domain.Common.Results;

public readonly record struct Error(string Code, string Description)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}

