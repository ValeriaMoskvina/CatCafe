using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Maps.Repositories;

namespace CatCafe.Server.Application.Cafe.Services;

public class CafeService : ICafeService
{
    private readonly IMapRepository _mapRepository;
    private readonly ICatRepository _catRepository;

    public CafeService(IMapRepository mapRepository, ICatRepository catRepository)
    {
        _mapRepository = mapRepository;
        _catRepository = catRepository;
    }

    public Task<Result<CafeMapDto>> GetCafeMapAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result<IReadOnlyList<CatDto>>> GetActiveCatsAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}

