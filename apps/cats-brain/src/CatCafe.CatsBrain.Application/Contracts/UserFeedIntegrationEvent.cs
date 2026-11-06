namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record UserFeedIntegrationEvent(
    Guid CatId,
    Guid UserId,
    DateTimeOffset Timestamp
);
