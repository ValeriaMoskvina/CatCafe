using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Application.Users.Services;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;
using CatCafe.Server.Domain.Users.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CatCafe.Server.UnitTests.Application;

public class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly List<RefreshToken> _tokens = new();
    public IReadOnlyList<RefreshToken> Tokens => _tokens.AsReadOnly();

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_tokens.FirstOrDefault(t => t.TokenHash == tokenHash));
    }

    public Task<IReadOnlyList<RefreshToken>> GetByFamilyIdAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<RefreshToken>>(_tokens.Where(t => t.FamilyId == familyId).ToList());
    }

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        _tokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var t in _tokens.Where(t => t.FamilyId == familyId && !t.IsRevoked))
        {
            t.Revoke(reason, now);
        }
        return Task.CompletedTask;
    }
}

public class RefreshTokenServiceTests
{
    private readonly FakeUserRepository _userRepo = new();
    private readonly FakeRefreshTokenRepository _refreshTokenRepo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly IPasswordHasher _hasher = new PasswordHasher();
    private readonly ITokenService _tokenService = new TokenService(
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "UnitTestJwtSigningSecretKeyMinimum32Bytes!"
            })
            .Build());

    private UserService CreateService() =>
        new(_userRepo, _uow, _hasher, _tokenService, _refreshTokenRepo);

    [Fact]
    public async Task RegisterAndLogin_ReturnsAccessTokenAndRefreshToken()
    {
        var service = CreateService();

        var regResult = await service.RegisterAsync(new RegisterUserRequest("Eve", "eve@catcafe.local", "securepassword123"));
        regResult.IsSuccess.Should().BeTrue();
        regResult.Value.Token.Should().NotBeNullOrWhiteSpace();
        regResult.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var loginResult = await service.LoginAsync(new LoginUserRequest("eve@catcafe.local", "securepassword123"));
        loginResult.IsSuccess.Should().BeTrue();
        loginResult.Value.Token.Should().NotBeNullOrWhiteSpace();
        loginResult.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();

        _refreshTokenRepo.Tokens.Should().HaveCount(2);
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesTokenSuccessfully()
    {
        var service = CreateService();

        var reg = await service.RegisterAsync(new RegisterUserRequest("Frank", "frank@catcafe.local", "securepassword123"));
        var initialRefreshToken = reg.Value.RefreshToken;

        var refreshResult = await service.RefreshTokenAsync(initialRefreshToken);

        refreshResult.IsSuccess.Should().BeTrue();
        refreshResult.Value.Token.Should().NotBeNullOrWhiteSpace();
        refreshResult.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
        refreshResult.Value.RefreshToken.Should().NotBe(initialRefreshToken);

        var oldHash = _tokenService.HashToken(initialRefreshToken);
        var oldStoredToken = await _refreshTokenRepo.GetByTokenHashAsync(oldHash);
        oldStoredToken.Should().NotBeNull();
        oldStoredToken!.IsUsed.Should().BeTrue();
        oldStoredToken.UsedAtUtc.Should().NotBeNull();

        var newHash = _tokenService.HashToken(refreshResult.Value.RefreshToken);
        var newStoredToken = await _refreshTokenRepo.GetByTokenHashAsync(newHash);
        newStoredToken.Should().NotBeNull();
        newStoredToken!.FamilyId.Should().Be(oldStoredToken.FamilyId);
        newStoredToken.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshTokenAsync_ReusedToken_DetectsTheftAndRevokesEntireFamily()
    {
        var service = CreateService();

        var reg = await service.RegisterAsync(new RegisterUserRequest("Grace", "grace@catcafe.local", "securepassword123"));
        var token1 = reg.Value.RefreshToken;

        var rotate1 = await service.RefreshTokenAsync(token1);
        rotate1.IsSuccess.Should().BeTrue();
        var token2 = rotate1.Value.RefreshToken;

        var replayResult = await service.RefreshTokenAsync(token1);
        replayResult.IsFailure.Should().BeTrue();
        replayResult.Error.Code.Should().Be(UserErrors.RefreshTokenReused.Code);

        var token2Hash = _tokenService.HashToken(token2);
        var storedToken2 = await _refreshTokenRepo.GetByTokenHashAsync(token2Hash);
        storedToken2.Should().NotBeNull();
        storedToken2!.IsRevoked.Should().BeTrue();

        var token2Refresh = await service.RefreshTokenAsync(token2);
        token2Refresh.IsFailure.Should().BeTrue();
        token2Refresh.Error.Code.Should().Be(UserErrors.InvalidRefreshToken.Code);
    }

    [Fact]
    public async Task RefreshTokenAsync_ExpiredToken_ReturnsExpiredError()
    {
        var service = CreateService();

        var reg = await service.RegisterAsync(new RegisterUserRequest("Heidi", "heidi@catcafe.local", "securepassword123"));
        var rawToken = reg.Value.RefreshToken;
        var tokenHash = _tokenService.HashToken(rawToken);

        var storedToken = await _refreshTokenRepo.GetByTokenHashAsync(tokenHash);
        var expiredToken = new RefreshToken(
            id: Guid.NewGuid(),
            userId: storedToken!.UserId,
            tokenHash: _tokenService.HashToken("expired-raw-token"),
            familyId: Guid.NewGuid(),
            createdAtUtc: DateTimeOffset.UtcNow.AddDays(-10),
            expiresAtUtc: DateTimeOffset.UtcNow.AddDays(-1));
        await _refreshTokenRepo.AddAsync(expiredToken);

        var refreshResult = await service.RefreshTokenAsync("expired-raw-token");
        refreshResult.IsFailure.Should().BeTrue();
        refreshResult.Error.Code.Should().Be(UserErrors.ExpiredRefreshToken.Code);
    }

    [Fact]
    public async Task RevokeTokenAsync_ValidToken_RevokesFamilyAndPreventsRefresh()
    {
        var service = CreateService();

        var reg = await service.RegisterAsync(new RegisterUserRequest("Ivan", "ivan@catcafe.local", "securepassword123"));
        var rawToken = reg.Value.RefreshToken;

        var revokeResult = await service.RevokeTokenAsync(rawToken);
        revokeResult.IsSuccess.Should().BeTrue();

        var refreshResult = await service.RefreshTokenAsync(rawToken);
        refreshResult.IsFailure.Should().BeTrue();
        refreshResult.Error.Code.Should().Be(UserErrors.InvalidRefreshToken.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("too-short-secret")]
    public void TokenService_WhenSecretMissingOrTooShort_ThrowsInvalidOperationException(string? secret)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = secret
            })
            .Build();

        var act = () => new TokenService(config);

        act.Should().Throw<InvalidOperationException>();
    }
}
