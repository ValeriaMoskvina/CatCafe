using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record CatMovementUpdateIntegrationEvent(
    Guid CatId,
    long MovementVersion,
    CatActionType Action,
    Position StartPosition,
    Position TargetPosition,
    double Speed,
    DateTimeOffset StartedAt
);
