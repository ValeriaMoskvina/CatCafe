using CatCafe.Server.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Hubs;

[Authorize]
public class CafeHub : Hub<ICafeHubClient>
{
    public const string CafeRoomGroupName = "CafeRoom";
    private readonly ILogger<CafeHub> _logger;

    public CafeHub(ILogger<CafeHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "SignalR client connected. ConnectionId: {ConnectionId}, User: {UserId}",
            Context.ConnectionId,
            Context.UserIdentifier ?? "anonymous");

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception != null)
        {
            _logger.LogWarning(
                exception,
                "SignalR client disconnected with error. ConnectionId: {ConnectionId}, User: {UserId}",
                Context.ConnectionId,
                Context.UserIdentifier ?? "anonymous");
        }
        else
        {
            _logger.LogInformation(
                "SignalR client disconnected. ConnectionId: {ConnectionId}, User: {UserId}",
                Context.ConnectionId,
                Context.UserIdentifier ?? "anonymous");
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinCafe()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, CafeRoomGroupName);
        _logger.LogInformation(
            "SignalR client {ConnectionId} joined group {GroupName}",
            Context.ConnectionId,
            CafeRoomGroupName);
    }

    public async Task LeaveCafe()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, CafeRoomGroupName);
        _logger.LogInformation(
            "SignalR client {ConnectionId} left group {GroupName}",
            Context.ConnectionId,
            CafeRoomGroupName);
    }
}
