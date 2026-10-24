using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Models;

namespace CatCafe.Server.Application.Common.Interfaces;

public interface ICatEventsBroadcaster
{
    Task BroadcastCatMovedAsync(CatMovementDto movement, CancellationToken cancellationToken = default);
    Task BroadcastCatActionStartedAsync(CatActionDto action, CancellationToken cancellationToken = default);
    Task BroadcastCatStateUpdatedAsync(Guid catId, CatStateDto state, CancellationToken cancellationToken = default);
    Task BroadcastCatDiedAsync(Guid catId, CancellationToken cancellationToken = default);
}
