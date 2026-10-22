namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Входящее событие от Server: игрок покормил кота.
/// </summary>
public sealed record UserFeedIntegrationEvent(
    Guid CatId,
    Guid UserId,
    DateTimeOffset Timestamp
);
