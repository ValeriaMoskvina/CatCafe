using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Application.Contracts;

/// <summary>
/// Входящее событие от Server: создан новый кот, необходимо начать отслеживать его показатели.
/// </summary>
public sealed record CatCreatedIntegrationEvent(
    Guid CatId,
    Guid OwnerId,
    string Name,
    CatCoefficients Coefficients,
    DateTimeOffset CreatedAt
);
