using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;
using CatCafe.Server.Domain.Users.Repositories;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Application.Users.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository? _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ILogger<UserService>? _logger;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRefreshTokenRepository? refreshTokenRepository = null,
        ILogger<UserService>? logger = null)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _refreshTokenRepository = refreshTokenRepository;
        _logger = logger;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return Result.Failure<AuthResponse>(UserErrors.EmptyUserName);
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return Result.Failure<AuthResponse>(UserErrors.EmptyEmail);
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            return Result.Failure<AuthResponse>(Error.Validation("User.InvalidPassword", "Пароль должен содержать не менее 6 символов."));
        }

        var existingUser = await _userRepository.GetByEmailAsync(request.Email, ct);
        if (existingUser != null)
        {
            return Result.Failure<AuthResponse>(UserErrors.EmailAlreadyExists);
        }

        var hashedPassword = _passwordHasher.HashPassword(request.Password);
        var user = new User(Guid.NewGuid(), request.Username, request.Email, hashedPassword);

        await _userRepository.AddAsync(user, ct);

        string rawRefreshToken = string.Empty;
        if (_refreshTokenRepository != null)
        {
            var (raw, hash) = _tokenService.GenerateRefreshToken();
            rawRefreshToken = raw;
            var now = DateTimeOffset.UtcNow;
            var refreshToken = new RefreshToken(
                id: Guid.NewGuid(),
                userId: user.Id,
                tokenHash: hash,
                familyId: Guid.NewGuid(),
                createdAtUtc: now,
                expiresAtUtc: now.AddDays(7));

            await _refreshTokenRepository.AddAsync(refreshToken, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.UserName);
        return Result.Success(new AuthResponse(token, user.Id, user.UserName, user.Email, rawRefreshToken));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginUserRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidCredentials);
        }

        var user = await _userRepository.GetByEmailAsync(request.Email, ct);
        if (user == null)
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidCredentials);
        }

        var isPasswordValid = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidCredentials);
        }

        string rawRefreshToken = string.Empty;
        if (_refreshTokenRepository != null)
        {
            var (raw, hash) = _tokenService.GenerateRefreshToken();
            rawRefreshToken = raw;
            var now = DateTimeOffset.UtcNow;
            var refreshToken = new RefreshToken(
                id: Guid.NewGuid(),
                userId: user.Id,
                tokenHash: hash,
                familyId: Guid.NewGuid(),
                createdAtUtc: now,
                expiresAtUtc: now.AddDays(7));

            await _refreshTokenRepository.AddAsync(refreshToken, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.UserName);
        return Result.Success(new AuthResponse(token, user.Id, user.UserName, user.Email, rawRefreshToken));
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(string rawRefreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidRefreshToken);
        }

        if (_refreshTokenRepository == null)
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidRefreshToken);
        }

        var tokenHash = _tokenService.HashToken(rawRefreshToken);
        var storedToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, ct);
        if (storedToken == null)
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidRefreshToken);
        }

        // 1. REUSE DETECTION: Attempt to use already consumed token
        if (storedToken.IsUsed)
        {
            _logger?.LogWarning(
                "Security alert: Refresh token reuse detected for FamilyId {FamilyId}, UserId {UserId}. Revoking family.",
                storedToken.FamilyId,
                storedToken.UserId);

            await _refreshTokenRepository.RevokeFamilyAsync(
                storedToken.FamilyId,
                "AutomaticRevocation: Token reuse detected",
                ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result.Failure<AuthResponse>(UserErrors.RefreshTokenReused);
        }

        // 2. REVOKED CHECK
        if (storedToken.IsRevoked)
        {
            return Result.Failure<AuthResponse>(UserErrors.InvalidRefreshToken);
        }

        // 3. EXPIRATION CHECK
        if (storedToken.IsExpired)
        {
            return Result.Failure<AuthResponse>(UserErrors.ExpiredRefreshToken);
        }

        // 4. VERIFY USER
        var user = await _userRepository.GetByIdAsync(storedToken.UserId, ct);
        if (user == null)
        {
            return Result.Failure<AuthResponse>(UserErrors.NotFound);
        }

        // 5. ROTATION
        var (newRawToken, newTokenHash) = _tokenService.GenerateRefreshToken();
        var now = DateTimeOffset.UtcNow;
        var newRefreshToken = new RefreshToken(
            id: Guid.NewGuid(),
            userId: user.Id,
            tokenHash: newTokenHash,
            familyId: storedToken.FamilyId,
            createdAtUtc: now,
            expiresAtUtc: now.AddDays(7));

        storedToken.MarkUsed(newRefreshToken.Id, now);

        await _refreshTokenRepository.UpdateAsync(storedToken, ct);
        await _refreshTokenRepository.AddAsync(newRefreshToken, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var newAccessToken = _tokenService.GenerateToken(user.Id, user.Email, user.UserName);
        return Result.Success(new AuthResponse(newAccessToken, user.Id, user.UserName, user.Email, newRawToken));
    }

    public async Task<Result> RevokeTokenAsync(string rawRefreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Result.Failure(UserErrors.InvalidRefreshToken);
        }

        if (_refreshTokenRepository == null)
        {
            return Result.Failure(UserErrors.InvalidRefreshToken);
        }

        var tokenHash = _tokenService.HashToken(rawRefreshToken);
        var storedToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, ct);
        if (storedToken == null)
        {
            return Result.Failure(UserErrors.InvalidRefreshToken);
        }

        if (!storedToken.IsRevoked)
        {
            await _refreshTokenRepository.RevokeFamilyAsync(storedToken.FamilyId, "UserRequestedRevocation", ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);
        if (user == null)
        {
            return Result.Failure<UserDto>(UserErrors.NotFound);
        }

        return Result.Success(new UserDto(user.Id, user.UserName, user.Email, user.CatIds));
    }
}
