namespace CatCafe.Server.Api.Contracts.Auth;

public sealed record RegisterRequest(string UserName, string Email, string Password);
public sealed record LoginRequest(string Login, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType = "Bearer"
);

