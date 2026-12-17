using System.Diagnostics;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ContractMovementDto = CatCafe.Contracts.Models.CatMovementDto;
using CommonStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.Server.Infrastructure.Broadcasting;

public class SignalRCatEventsBroadcaster : ICatEventsBroadcaster
{
    private static readonly ActivitySource SignalRSource = new("CatCafe.Server");

    private readonly IHubContext<CafeHub, ICafeHubClient> _hubContext;
    private readonly ILogger<SignalRCatEventsBroadcaster> _logger;

    public SignalRCatEventsBroadcaster(
        IHubContext<CafeHub, ICafeHubClient> hubContext,
        ILogger<SignalRCatEventsBroadcaster>? logger = null)
    {
        _hubContext = hubContext;
        _logger = logger ?? NullLogger<SignalRCatEventsBroadcaster>.Instance;
    }

    public Task BroadcastCatCreatedAsync(CatDto cat, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedCat = string.IsNullOrEmpty(cat.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? cat with { TraceParent = activeTraceParent }
            : cat;

        return ExecuteBroadcastAsync("CatCreated", enrichedCat.Id, () => _hubContext.Clients.All.CatCreated(enrichedCat));
    }

    public Task BroadcastCatMovedAsync(ContractMovementDto movement, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedMovement = string.IsNullOrEmpty(movement.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? movement with { TraceParent = activeTraceParent }
            : movement;

        return ExecuteBroadcastAsync("CatMoved", enrichedMovement.CatId, () => _hubContext.Clients.All.CatMoved(enrichedMovement));
    }

    public Task BroadcastCatActionStartedAsync(CatActionDto action, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedAction = string.IsNullOrEmpty(action.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? action with { TraceParent = activeTraceParent }
            : action;

        return ExecuteBroadcastAsync("CatActionStarted", enrichedAction.ActorCatId, () => _hubContext.Clients.All.CatActionStarted(enrichedAction));
    }

    public Task BroadcastCatFedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        return ExecuteBroadcastAsync("CatFed", catId, () => _hubContext.Clients.All.CatFed(catId, userId, activeTraceParent));
    }

    public Task BroadcastCatPettedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        return ExecuteBroadcastAsync("CatPetted", catId, () => _hubContext.Clients.All.CatPetted(catId, userId, activeTraceParent));
    }

    public Task BroadcastCatStateUpdatedAsync(Guid catId, CommonStateDto state, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        var enrichedState = string.IsNullOrEmpty(state.TraceParent) && !string.IsNullOrEmpty(activeTraceParent)
            ? state with { TraceParent = activeTraceParent }
            : state;

        return ExecuteBroadcastAsync("CatStateUpdated", catId, () => _hubContext.Clients.All.CatStateUpdated(catId, enrichedState));
    }

    public Task BroadcastCatDiedAsync(Guid catId, CancellationToken cancellationToken = default)
    {
        var activeTraceParent = Activity.Current?.Id;
        return ExecuteBroadcastAsync("CatDied", catId, () => _hubContext.Clients.All.CatDied(catId, activeTraceParent));
    }

    private async Task ExecuteBroadcastAsync(string eventName, Guid catId, Func<Task> sendAction)
    {
        using var activity = SignalRSource.StartActivity($"SignalR.Broadcast {eventName}", ActivityKind.Producer);
        if (activity != null)
        {
            activity.SetTag("messaging.system", "signalr");
            activity.SetTag("messaging.operation", "broadcast");
            activity.SetTag("signalr.event", eventName);
            activity.SetTag("cat.id", catId.ToString());
        }

        try
        {
            await sendAction();
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
            {
                ["exception.type"] = ex.GetType().FullName ?? ex.GetType().Name,
                ["exception.message"] = ex.Message
            }));
            _logger.LogError(ex, "Failed to broadcast SignalR event {EventName} for cat {CatId}", eventName, catId);
            throw;
        }
    }
}
