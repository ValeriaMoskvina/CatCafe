namespace CatCafe.Server.Application.Common.Security;

public interface ITokenService
{
    string GenerateToken(Guid userId, string email, string username);
}

