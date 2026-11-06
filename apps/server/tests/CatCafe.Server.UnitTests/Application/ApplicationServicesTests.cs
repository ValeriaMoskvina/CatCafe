using CatCafe.Server.Application.Cafe.Services;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Cats.Services;
using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Application.Users.Services;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.Services;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Maps;
using CatCafe.Server.Domain.Maps.Repositories;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;

namespace CatCafe.Server.UnitTests.Application;

public class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCalls { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCalls++;
        return Task.FromResult(1);
    }
}

public class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users = new();

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_users.FirstOrDefault(u => u.Id == id));
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)));
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _users.Add(user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

public class FakeCatRepository : ICatRepository
{
    private readonly List<Cat> _cats = new();

    public Task<Cat?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_cats.FirstOrDefault(c => c.Id == id));
    }

    public Task<IReadOnlyList<Cat>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Cat>>(_cats.Where(c => c.OwnerId == ownerId).ToList());
    }

    public Task<IReadOnlyList<Cat>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Cat>>(_cats.ToList());
    }

    public Task<int> CountByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_cats.Count(c => c.OwnerId == ownerId));
    }

    public Task AddAsync(Cat cat, CancellationToken cancellationToken = default)
    {
        _cats.Add(cat);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Cat cat, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

public class FakeMapRepository : IMapRepository
{
    private readonly List<Map> _maps = new();

    public FakeMapRepository(IEnumerable<Map>? initialMaps = null)
    {
        if (initialMaps != null)
        {
            _maps.AddRange(initialMaps);
        }
    }

    public Task<Map?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_maps.FirstOrDefault(m => m.Id == id));
    }

    public Task<IReadOnlyList<Map>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Map>>(_maps.ToList());
    }
}

public class ApplicationServicesTests
{
    private readonly FakeUserRepository _userRepo = new();
    private readonly FakeCatRepository _catRepo = new();
    private readonly FakeMapRepository _mapRepo = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly IPasswordHasher _hasher = new PasswordHasher();
    private readonly ITokenService _tokenService = new TokenService();
    private readonly ICatCreationDomainService _catCreationService = new CatCreationDomainService();

    [Fact]
    public async Task UserService_RegisterAndLogin_Success()
    {
        var userService = new UserService(_userRepo, _uow, _hasher, _tokenService);

        var regResult = await userService.RegisterAsync(new RegisterUserRequest("Alice", "alice@catcafe.local", "securepassword123"));
        Assert.True(regResult.IsSuccess);
        Assert.Equal("Alice", regResult.Value.Username);
        Assert.NotEmpty(regResult.Value.Token);

        var loginResult = await userService.LoginAsync(new LoginUserRequest("alice@catcafe.local", "securepassword123"));
        Assert.True(loginResult.IsSuccess);
        Assert.Equal(regResult.Value.UserId, loginResult.Value.UserId);

        var wrongLogin = await userService.LoginAsync(new LoginUserRequest("alice@catcafe.local", "wrongpassword"));
        Assert.True(wrongLogin.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, wrongLogin.Error.Type);
    }

    [Fact]
    public async Task CatService_CreateCat_EnforcesLimitAndCreatesSuccessfully()
    {
        var userService = new UserService(_userRepo, _uow, _hasher, _tokenService);
        var regResult = await userService.RegisterAsync(new RegisterUserRequest("Bob", "bob@catcafe.local", "securepassword123"));
        var userId = regResult.Value.UserId;

        var catService = new CatService(_catRepo, _userRepo, _catCreationService, _uow);

        // 1st cat
        var c1 = await catService.CreateCatAsync(userId, new CreateCatRequest("Murzik", Gender.Male, CatBreed.BritishShorthair, CoatColor.Black, CharacterType.Friendly));
        Assert.True(c1.IsSuccess);

        // 2nd cat
        var c2 = await catService.CreateCatAsync(userId, new CreateCatRequest("Ryzhik", Gender.Male, CatBreed.MaineCoon, CoatColor.Orange, CharacterType.Normal));
        Assert.True(c2.IsSuccess);

        // 3rd cat
        var c3 = await catService.CreateCatAsync(userId, new CreateCatRequest("Snezhok", Gender.Male, CatBreed.BritishShorthair, CoatColor.White, CharacterType.Aggressive));
        Assert.True(c3.IsSuccess);

        // 4th cat (should fail with limit exceeded)
        var c4 = await catService.CreateCatAsync(userId, new CreateCatRequest("Pushok", Gender.Male, CatBreed.MaineCoon, CoatColor.Grey, CharacterType.Friendly));
        Assert.True(c4.IsFailure);

        // Now cat 1 dies -> frees slot for a new cat
        var deadState = new CatStateSnapshot(health: 0, hunger: 100, happiness: 0, deathTime: DateTimeOffset.UtcNow);
        var deathResult = await catService.ApplyStateUpdateAsync(c1.Value.Id, deadState);
        Assert.True(deathResult.IsSuccess);

        // Now creating the 4th cat must succeed
        var c4Retry = await catService.CreateCatAsync(userId, new CreateCatRequest("Pushok", Gender.Male, CatBreed.MaineCoon, CoatColor.Grey, CharacterType.Friendly));
        Assert.True(c4Retry.IsSuccess);
    }

    [Fact]
    public async Task CafeService_ReturnsDefaultMap_AndActiveCats()
    {
        var cafeService = new CafeService(_mapRepo, _catRepo);

        var mapResult = await cafeService.GetCafeMapAsync();
        Assert.True(mapResult.IsSuccess);
        Assert.Equal(100f, mapResult.Value.Width);
        Assert.Equal(100f, mapResult.Value.Height);

        var activeCatsResult = await cafeService.GetActiveCatsAsync();
        Assert.True(activeCatsResult.IsSuccess);
        Assert.Empty(activeCatsResult.Value);
    }
}
