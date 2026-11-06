using CatCafe.CatsWorker.Domain.Enums;

namespace CatCafe.CatsWorker.Application.Contracts;

public sealed record CatDiedIntegrationEvent(
    Guid CatId,
    DeathReason Reason,
    DateTimeOffset DiedAt
);
