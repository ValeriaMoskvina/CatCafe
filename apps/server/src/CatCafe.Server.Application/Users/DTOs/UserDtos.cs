namespace CatCafe.Server.Application.Users.DTOs;

public sealed record RegisterUserRequest(string Username, string Email, string Password);

public sealed record LoginUserRequest(string Email, string Password);

public sealed record AuthResponse(
    string Token,
    Guid UserId,
    string Username,
    string Email,
    string RefreshToken = "");

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record RevokeTokenRequest(string RefreshToken);

public sealed record UserDto(Guid Id, string Username, string Email, IReadOnlyCollection<Guid> CatIds);
