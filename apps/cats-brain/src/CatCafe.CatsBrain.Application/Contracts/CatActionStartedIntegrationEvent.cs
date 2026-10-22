using CatCafe.CatsBrain.Domain.Enums;

namespace CatCafe.CatsBrain.Application.Contracts;

/// <summary>
/// Исходящее событие для Server и Frontend: старт дискретного действия кота.
/// </summary>
public sealed record CatActionStartedIntegrationEvent(
    Guid CatId,
    CatActionType Action,
    Guid? TargetCatId,
    double DurationSeconds,
    DateTimeOffset StartedAt
);
