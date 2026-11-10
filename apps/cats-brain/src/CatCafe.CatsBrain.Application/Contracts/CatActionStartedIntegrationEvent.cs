using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record CatActionStartedIntegrationEvent(
    Guid CatId,
    CatActionType Action,
    Guid? TargetCatId,
    double DurationSeconds,
    DateTimeOffset StartedAt,
    Guid ActionId = default
);
