using CatCafe.Server.Domain.Cats.Enums;

namespace CatCafe.Server.Domain.Cats.ValueObjects;

public sealed record CatCharacter(CharacterType Type, string Name)
{
    public static CatCharacter Aggressive => new(CharacterType.Aggressive, "Агрессивный");
    public static CatCharacter Normal => new(CharacterType.Normal, "Нормик");
    public static CatCharacter Friendly => new(CharacterType.Friendly, "Добрый");
    public static CatCharacter Default() => Normal;

    public static CatCharacter FromType(CharacterType type) => type switch
    {
        CharacterType.Aggressive => Aggressive,
        CharacterType.Normal => Normal,
        CharacterType.Friendly => Friendly,
        _ => Normal
    };
}
