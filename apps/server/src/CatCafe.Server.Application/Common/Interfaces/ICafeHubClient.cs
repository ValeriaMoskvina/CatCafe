using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Common.Models;
using ContractMovementDto = CatCafe.Contracts.Models.CatMovementDto;
using CommonStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.Server.Application.Common.Interfaces;

public interface ICafeHubClient
{
    Task CatCreated(CatDto cat);
    Task CatMoved(ContractMovementDto movement);
    Task CatActionStarted(CatActionDto action);
    Task CatFed(Guid catId, Guid userId, string? traceParent = null);
    Task CatPetted(Guid catId, Guid userId, string? traceParent = null);
    Task CatStateUpdated(Guid catId, CommonStateDto state);
    Task CatDied(Guid catId, string? traceParent = null);
}
