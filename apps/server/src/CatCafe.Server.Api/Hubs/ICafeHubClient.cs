using CatCafe.Server.Application.Cats.DTOs;

namespace CatCafe.Server.Api.Hubs;

public interface ICafeHubClient
{
    Task CatCreated(CatDto cat);
    Task CatMoved(CatMovementDto movement);
    Task CatActionStarted(Guid catId, string action, Guid? targetCatId);
    Task CatFed(Guid catId, Guid userId);
    Task CatPetted(Guid catId, Guid userId);
    Task CatStateUpdated(Guid catId, CatStateDto state);
    Task CatDied(Guid catId);
}

