using CatCafe.Server.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace CatCafe.Server.Infrastructure.Hubs;

public class CafeHub : Hub<ICafeHubClient>
{
    public async Task JoinCafe()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "CafeRoom");
    }

    public async Task LeaveCafe()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "CafeRoom");
    }
}
