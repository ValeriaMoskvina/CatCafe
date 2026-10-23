using CatCafe.CatsWorker.Domain.Enums;

namespace CatCafe.CatsWorker.Application.Contracts;

/// <summary>
/// Исходящее событие для Server: кот погиб (от голода, тоски или травм).
/// </summary>
public sealed record CatDiedIntegrationEvent(
    Guid CatId,
    DeathReason Reason,
    DateTimeOffset DiedAt
);
