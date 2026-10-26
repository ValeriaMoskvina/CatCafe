using CatCafe.Server.Api.Hubs;
using CatCafe.Server.Application.Cats.DTOs;
using Microsoft.AspNetCore.SignalR;

namespace CatCafe.Server.Api.Services;

public interface ICafeNotificationService
{
    Task NotifyCatCreatedAsync(CatDto cat);
    Task NotifyCatMovedAsync(CatMovementDto movement);
    Task NotifyCatActionStartedAsync(Guid catId, string action, Guid? targetCatId);
    Task NotifyCatFedAsync(Guid catId, Guid userId);
    Task NotifyCatPettedAsync(Guid catId, Guid userId);
    Task NotifyCatStateUpdatedAsync(Guid catId, CatStateDto state);
    Task NotifyCatDiedAsync(Guid catId);
}

public class CafeNotificationService : ICafeNotificationService
{
    private readonly IHubContext<CafeHub, ICafeHubClient> _hubContext;

    public CafeNotificationService(IHubContext<CafeHub, ICafeHubClient> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyCatCreatedAsync(CatDto cat) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatCreated(cat);

    public Task NotifyCatMovedAsync(CatMovementDto movement) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatMoved(movement);

    public Task NotifyCatActionStartedAsync(Guid catId, string action, Guid? targetCatId) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatActionStarted(catId, action, targetCatId);

    public Task NotifyCatFedAsync(Guid catId, Guid userId) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatFed(catId, userId);

    public Task NotifyCatPettedAsync(Guid catId, Guid userId) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatPetted(catId, userId);

    public Task NotifyCatStateUpdatedAsync(Guid catId, CatStateDto state) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatStateUpdated(catId, state);

    public Task NotifyCatDiedAsync(Guid catId) =>
        _hubContext.Clients.Group(CafeHub.CafeRoomGroupName).CatDied(catId);
}

