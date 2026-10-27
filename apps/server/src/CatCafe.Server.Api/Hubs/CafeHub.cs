using Microsoft.AspNetCore.SignalR;

namespace CatCafe.Server.Api.Hubs;

public class CafeHub : Hub<ICafeHubClient>
{
    public const string CafeRoomGroupName = "CafeRoom";

    public async Task JoinCafe()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, CafeRoomGroupName);
    }

    public async Task LeaveCafe()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, CafeRoomGroupName);
    }
}

