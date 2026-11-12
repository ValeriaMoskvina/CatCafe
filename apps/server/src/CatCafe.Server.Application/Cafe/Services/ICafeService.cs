using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Application.Cafe.Services;

public interface ICafeService
{
    Task<Result<CafeMapDto>> GetCafeMapAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<CatDto>>> GetActiveCatsAsync(int? limit = null, int? offset = null, CancellationToken ct = default);
}

