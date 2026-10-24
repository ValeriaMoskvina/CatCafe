using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CatCafe.Server.Infrastructure.Broadcasting;

public class SignalRCatEventsBroadcaster : ICatEventsBroadcaster
{
    private readonly IHubContext<CafeHub, ICafeHubClient> _hubContext;

    public SignalRCatEventsBroadcaster(IHubContext<CafeHub, ICafeHubClient> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task BroadcastCatMovedAsync(CatMovementDto movement, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatMoved(movement);
    }

    public Task BroadcastCatActionStartedAsync(CatActionDto action, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatActionStarted(action);
    }

    public Task BroadcastCatStateUpdatedAsync(Guid catId, CatStateDto state, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatStateUpdated(catId, state);
    }

    public Task BroadcastCatDiedAsync(Guid catId, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatDied(catId);
    }
}
