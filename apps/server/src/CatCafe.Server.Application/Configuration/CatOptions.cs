namespace CatCafe.Server.Application.Configuration;

public class CatOptions
{
    public const string SectionName = "Cats";

    public int MaxAllowedPerUser { get; init; } = 3;
}
