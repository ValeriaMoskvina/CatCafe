using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Application.Users.Services;

public interface IUserService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginUserRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, CancellationToken ct = default);
    Task<Result> RevokeTokenAsync(string refreshToken, CancellationToken ct = default);
    Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
