namespace CatCafe.Server.Application.Common.Security;

public interface ITokenService
{
    string GenerateToken(Guid userId, string email, string username);
    (string rawToken, string tokenHash) GenerateRefreshToken();
    string HashToken(string rawToken);
}
