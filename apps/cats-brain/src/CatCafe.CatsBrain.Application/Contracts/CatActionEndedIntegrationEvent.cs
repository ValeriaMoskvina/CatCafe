using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record CatActionEndedIntegrationEvent(
    Guid CatId,
    CatActionType Action,
    DateTimeOffset EndedAt
);
