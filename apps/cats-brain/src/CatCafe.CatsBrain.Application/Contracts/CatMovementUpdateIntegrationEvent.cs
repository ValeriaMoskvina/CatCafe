using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Исходящее событие для Server и Frontend: обновление вектора движения кота (Dead Reckoning).
/// Отправляется только при старте/смене пути или остановке кота.
/// </summary>
public sealed record CatMovementUpdateIntegrationEvent(
    Guid CatId,
    long MovementVersion,
    CatActionType Action,
    Position StartPosition,
    Position TargetPosition,
    double Speed,
    DateTimeOffset StartedAt
);
