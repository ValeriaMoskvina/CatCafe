using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.Services;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users.Repositories;

namespace CatCafe.Server.Application.Cats.Services;

public class CatService : ICatService
{
    private readonly ICatRepository _catRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICatCreationDomainService _catCreationDomainService;
    private readonly IUnitOfWork _unitOfWork;

    public CatService(
        ICatRepository catRepository,
        IUserRepository userRepository,
        ICatCreationDomainService catCreationDomainService,
        IUnitOfWork unitOfWork)
    {
        _catRepository = catRepository;
        _userRepository = userRepository;
        _catCreationDomainService = catCreationDomainService;
        _unitOfWork = unitOfWork;
    }

    public Task<Result<CatDto>> CreateCatAsync(Guid userId, CreateCatRequest request, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result<CatDto>> GetCatByIdAsync(Guid catId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result<IReadOnlyList<CatDto>>> GetUserCatsAsync(Guid userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result> FeedCatAsync(Guid catId, Guid userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result> PetCatAsync(Guid catId, Guid userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result> UpdateMovementAsync(Guid catId, UpdateCatMovementRequest request, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result> ApplyStateUpdateAsync(Guid catId, CatStateSnapshot newState, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}

