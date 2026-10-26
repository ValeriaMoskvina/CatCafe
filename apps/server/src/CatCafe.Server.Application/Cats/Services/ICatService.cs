using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Application.Cats.Services;

public interface ICatService
{
    Task<Result<CatDto>> CreateCatAsync(Guid userId, CreateCatRequest request, CancellationToken ct = default);
    Task<Result<CatDto>> GetCatByIdAsync(Guid catId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<CatDto>>> GetUserCatsAsync(Guid userId, CancellationToken ct = default);
    Task<Result> FeedCatAsync(Guid catId, Guid userId, CancellationToken ct = default);
    Task<Result> PetCatAsync(Guid catId, Guid userId, CancellationToken ct = default);
    Task<Result> UpdateMovementAsync(Guid catId, UpdateCatMovementRequest request, CancellationToken ct = default);
    Task<Result> ApplyStateUpdateAsync(Guid catId, CatStateSnapshot newState, CancellationToken ct = default);
}

