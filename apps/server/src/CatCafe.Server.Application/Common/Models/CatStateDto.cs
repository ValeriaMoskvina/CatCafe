namespace CatCafe.Server.Application.Common.Models;

public sealed record CatStateDto(
    int Health,
    int Hunger,
    int Happiness,
    int Energy,
    DateTimeOffset? DeathTime,
    string? TraceParent = null);
