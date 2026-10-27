using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Models;

namespace CatCafe.Server.Application.Common.Interfaces;

public interface ICafeHubClient
{
    Task CatCreated(object cat);
    Task CatMoved(CatMovementDto movement);
    Task CatActionStarted(CatActionDto action);
    Task CatFed(Guid catId, Guid userId);
    Task CatPetted(Guid catId, Guid userId);
    Task CatStateUpdated(Guid catId, CatStateDto state);
    Task CatDied(Guid catId);
}
