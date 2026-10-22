using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Исходящее событие для Server и Frontend: завершение дискретного действия кота.
/// </summary>
public sealed record CatActionEndedIntegrationEvent(
    Guid CatId,
    CatActionType Action,
    DateTimeOffset EndedAt
);
