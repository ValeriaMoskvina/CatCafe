using System.Diagnostics;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;
using ContractMovementDto = CatCafe.Contracts.Models.CatMovementDto;
using CommonStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.Server.Infrastructure.Broadcasting;

public class SignalRCatEventsBroadcaster : ICatEventsBroadcaster
{
    private readonly IHubContext<CafeHub, ICafeHubClient> _hubContext;

    public SignalRCatEventsBroadcaster(IHubContext<CafeHub, ICafeHubClient> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task BroadcastCatCreatedAsync(CatDto cat, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedCat = string.IsNullOrEmpty(cat.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? cat with { TraceParent = activeTraceParent }
            : cat;

        return _hubContext.Clients.All.CatCreated(enrichedCat);
    }

    public Task BroadcastCatMovedAsync(ContractMovementDto movement, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedMovement = string.IsNullOrEmpty(movement.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? movement with { TraceParent = activeTraceParent }
            : movement;

        return _hubContext.Clients.All.CatMoved(enrichedMovement);
    }

    public Task BroadcastCatActionStartedAsync(CatActionDto action, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedAction = string.IsNullOrEmpty(action.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? action with { TraceParent = activeTraceParent }
            : action;

        return _hubContext.Clients.All.CatActionStarted(enrichedAction);
    }

    public Task BroadcastCatFedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatFed(catId, userId, Activity.Current?.Id);
    }

    public Task BroadcastCatPettedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatPetted(catId, userId, Activity.Current?.Id);
    }

    public Task BroadcastCatStateUpdatedAsync(Guid catId, CommonStateDto state, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedState = string.IsNullOrEmpty(state.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? state with { TraceParent = activeTraceParent }
            : state;

        return _hubContext.Clients.All.CatStateUpdated(catId, enrichedState);
    }

    public Task BroadcastCatDiedAsync(Guid catId, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.CatDied(catId, Activity.Current?.Id);
    }
}
