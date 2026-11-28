using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Configuration;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Errors;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.Services;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;
using CatCafe.Server.Domain.Users.Repositories;
using Microsoft.Extensions.Options;

namespace CatCafe.Server.Application.Cats.Services;

public class CatService : ICatService
{
    private readonly ICatRepository _catRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICatCreationDomainService _catCreationDomainService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOptions<CatOptions>? _catOptions;
    private readonly IOptions<FeatureFlagsOptions>? _featureFlags;

    public CatService(
        ICatRepository catRepository,
        IUserRepository userRepository,
        ICatCreationDomainService catCreationDomainService,
        IUnitOfWork unitOfWork,
        IOptions<CatOptions>? catOptions = null,
        IOptions<FeatureFlagsOptions>? featureFlags = null)
    {
        _catRepository = catRepository;
        _userRepository = userRepository;
        _catCreationDomainService = catCreationDomainService;
        _unitOfWork = unitOfWork;
        _catOptions = catOptions;
        _featureFlags = featureFlags;
    }

    public async Task<Result<CatDto>> CreateCatAsync(Guid userId, CreateCatRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result.Failure<CatDto>(CatErrors.EmptyName);
        }

        User? user = null;
        if (userId != Guid.Empty)
        {
            user = await _userRepository.GetByIdAsync(userId, ct);
        }

        if (user == null)
        {
            return Result.Failure<CatDto>(UserErrors.NotFound);
        }

        var maxCatsAllowed = GetMaxCatsAllowed();
        if (!user.CanAddCat(maxCatsAllowed))
        {
            return Result.Failure<CatDto>(UserErrors.CatLimitExceeded);
        }

        var character = CatCharacter.FromType(request.Character);
        var coefficients = request.Character switch
        {
            CharacterType.Aggressive => new CatCoefficients(Tactility: 0.7f, Happiness: 1.0f, Satiety: 1.2f),
            CharacterType.Friendly => new CatCoefficients(Tactility: 1.5f, Happiness: 1.2f, Satiety: 0.9f),
            _ => CatCoefficients.Default()
        };

        var createResult = _catCreationDomainService.CreateCat(
            user,
            request.Name,
            request.Gender,
            request.CoatColor,
            request.Breed,
            character,
            coefficients,
            CatCreationDomainService.DefaultEntrancePosition,
            maxCatsAllowed);

        if (createResult.IsFailure)
        {
            return Result.Failure<CatDto>(createResult.Error);
        }

        var cat = createResult.Value;

        await _catRepository.AddAsync(cat, ct);
        await _userRepository.UpdateAsync(user, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(cat.ToDto());
    }

    public async Task<Result<CatDto>> GetCatByIdAsync(Guid catId, CancellationToken ct = default)
    {
        var cat = await _catRepository.GetByIdAsync(catId, ct);
        if (cat == null)
        {
            return Result.Failure<CatDto>(CatErrors.NotFound);
        }

        return Result.Success(cat.ToDto());
    }

    public async Task<Result<IReadOnlyList<CatDto>>> GetUserCatsAsync(Guid userId, CancellationToken ct = default)
    {
        var cats = await _catRepository.GetByOwnerIdAsync(userId, ct);
        var dtos = cats.Select(c => c.ToDto()).ToList();
        return Result.Success<IReadOnlyList<CatDto>>(dtos);
    }

    public Task<Result> FeedCatAsync(Guid catId, Guid userId, CancellationToken ct = default)
    {
        return InteractWithRetryAsync(catId, cat => cat.Feed(userId), ct);
    }

    public Task<Result> PetCatAsync(Guid catId, Guid userId, CancellationToken ct = default)
    {
        return InteractWithRetryAsync(catId, cat => cat.Pet(userId), ct);
    }

    private async Task<Result> InteractWithRetryAsync(
        Guid catId,
        Func<CatCafe.Server.Domain.Cats.Cat, Result> applyAction,
        CancellationToken ct)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            var cat = await _catRepository.GetByIdAsync(catId, ct);
            if (cat == null)
            {
                return Result.Failure(CatErrors.NotFound);
            }

            var actionResult = applyAction(cat);
            if (actionResult.IsFailure)
            {
                return actionResult;
            }

            await _catRepository.UpdateAsync(cat, ct);
            try
            {
                await _unitOfWork.SaveChangesAsync(ct);
                return Result.Success();
            }
            catch (Exception ex) when (attempt < maxAttempts && ex.GetType().Name == "DbUpdateConcurrencyException")
            {
                cat.ClearDomainEvents();
                _unitOfWork.ClearTracking();
            }
        }
    }

    public async Task<Result> UpdateMovementAsync(Guid catId, UpdateCatMovementRequest request, CancellationToken ct = default)
    {
        var cat = await _catRepository.GetByIdAsync(catId, ct);
        if (cat == null)
        {
            return Result.Failure(CatErrors.NotFound);
        }

        var newMovement = new CatMovement(
            request.MovementVersion,
            request.Action,
            request.StartPosition,
            request.TargetPosition,
            request.Speed,
            request.StartedAt);

        cat.UpdateMovement(newMovement);
        await _catRepository.UpdateAsync(cat, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result> ApplyStateUpdateAsync(Guid catId, CatStateSnapshot newState, CancellationToken ct = default)
    {
        var cat = await _catRepository.GetByIdAsync(catId, ct);
        if (cat == null)
        {
            return Result.Failure(CatErrors.NotFound);
        }

        cat.UpdateState(newState);

        if (!cat.IsAlive)
        {
            var user = await _userRepository.GetByIdAsync(cat.OwnerId, ct);
            if (user != null)
            {
                user.RemoveCat(cat.Id);
                await _userRepository.UpdateAsync(user, ct);
            }
        }

        await _catRepository.UpdateAsync(cat, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private int GetMaxCatsAllowed()
    {
        if (_featureFlags?.Value?.IncreasedCatLimit == true)
        {
            var increased = _featureFlags.Value.IncreasedMaxCatsPerUser;
            return increased > 0 ? increased : 10;
        }

        var configuredMax = _catOptions?.Value?.MaxAllowedPerUser;
        return configuredMax is > 0 ? configuredMax.Value : User.MaxCatsAllowed;
    }
}
