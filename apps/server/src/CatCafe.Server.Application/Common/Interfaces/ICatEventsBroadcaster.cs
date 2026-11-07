using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Common.Models;
using ContractMovementDto = CatCafe.Contracts.Models.CatMovementDto;
using CommonStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.Server.Application.Common.Interfaces;

public interface ICatEventsBroadcaster
{
    Task BroadcastCatCreatedAsync(CatDto cat, CancellationToken cancellationToken = default);
    Task BroadcastCatMovedAsync(ContractMovementDto movement, CancellationToken cancellationToken = default);
    Task BroadcastCatActionStartedAsync(CatActionDto action, CancellationToken cancellationToken = default);
    Task BroadcastCatFedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default);
    Task BroadcastCatPettedAsync(Guid catId, Guid userId, CancellationToken cancellationToken = default);
    Task BroadcastCatStateUpdatedAsync(Guid catId, CommonStateDto state, CancellationToken cancellationToken = default);
    Task BroadcastCatDiedAsync(Guid catId, CancellationToken cancellationToken = default);
}
