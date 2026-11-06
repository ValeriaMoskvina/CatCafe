namespace CatCafe.CatsBrain.Application.Contracts;

public sealed record UserPetIntegrationEvent(
    Guid CatId,
    Guid UserId,
    DateTimeOffset Timestamp
);
