using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Application.Contracts;

public sealed record CatCreatedIntegrationEvent(
    Guid CatId,
    Guid OwnerId,
    string Name,
    CatCoefficients Coefficients,
    DateTimeOffset CreatedAt
);
