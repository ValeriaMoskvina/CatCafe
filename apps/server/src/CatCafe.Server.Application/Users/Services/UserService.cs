using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;
using CatCafe.Server.Domain.Users.Repositories;

namespace CatCafe.Server.Application.Users.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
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
        await _unitOfWork.SaveChangesAsync(ct);

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.UserName);
        return Result.Success(new AuthResponse(token, user.Id, user.UserName, user.Email));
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

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.UserName);
        return Result.Success(new AuthResponse(token, user.Id, user.UserName, user.Email));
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
