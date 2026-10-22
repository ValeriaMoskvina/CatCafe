namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Входящее событие от Server: игрок погладил кота.
/// </summary>
public sealed record UserPetIntegrationEvent(
    Guid CatId,
    Guid UserId,
    DateTimeOffset Timestamp
);
