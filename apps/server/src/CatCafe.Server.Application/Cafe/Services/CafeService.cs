using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Maps.Repositories;

namespace CatCafe.Server.Application.Cafe.Services;

public class CafeService : ICafeService
{
    private static readonly Guid DefaultMapId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Position DefaultEntrance = new(10f, 10f);

    private readonly IMapRepository _mapRepository;
    private readonly ICatRepository _catRepository;

    public CafeService(IMapRepository mapRepository, ICatRepository catRepository)
    {
        _mapRepository = mapRepository;
        _catRepository = catRepository;
    }

    public async Task<Result<CafeMapDto>> GetCafeMapAsync(CancellationToken ct = default)
    {
        var maps = await _mapRepository.GetAllAsync(ct);
        var map = maps.FirstOrDefault();

        if (map == null)
        {
            // Стандартная карта, если в базе данных нет ни одной карты
            return Result.Success(new CafeMapDto(
                DefaultMapId,
                100f,
                100f,
                DefaultEntrance
            ));
        }

        return Result.Success(new CafeMapDto(
            map.Id,
            map.Width,
            map.Height,
            DefaultEntrance
        ));
    }

    public async Task<Result<IReadOnlyList<CatDto>>> GetActiveCatsAsync(CancellationToken ct = default)
    {
        var cats = await _catRepository.GetAllAsync(ct);
        var activeCats = cats
            .Where(c => c.IsAlive)
            .Select(c => c.ToDto())
            .ToList();

        return Result.Success<IReadOnlyList<CatDto>>(activeCats);
    }
}
