namespace CatCafe.CatsWorker.Application.Contracts;

public sealed record CatStateUpdatedIntegrationEvent(
    Guid CatId,
    double Health,
    double Hunger,
    double Happiness,
    DateTimeOffset UpdatedAt
);
