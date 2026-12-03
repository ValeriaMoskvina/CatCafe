using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Repositories;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CatCafe.Server.IntegrationTests.Persistence;

[Collection("ServerIntegration")]
public class CatRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly string _connectionString;
    private CatCafeDbContext _dbContext = null!;
    private CatRepository _repository = null!;

    public CatRepositoryIntegrationTests(CatCafeWebApplicationFactory factory)
    {
        var csBuilder = new NpgsqlConnectionStringBuilder(factory.PostgresConnectionString)
        {
            Database = $"catcafe_repo_{Guid.NewGuid():N}"
        };
        _connectionString = csBuilder.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseNpgsql(_connectionString)
            .Options;

        _dbContext = new CatCafeDbContext(options);
        await _dbContext.Database.MigrateAsync();
        _repository = new CatRepository(_dbContext);
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }
    }

    private static User CreateUser() =>
        new(Guid.NewGuid(), "TestOwner", $"owner_{Guid.NewGuid():N}@catcafe.local", "hash123");

    private static Cat CreateCat(Guid ownerId, string name, int health, DateTimeOffset deathTime, Guid? id = null) =>
        new(
            id ?? Guid.NewGuid(),
            ownerId,
            name,
            Gender.Male,
            CoatColor.Black,
            CatBreed.BritishShorthair,
            CatCharacter.Friendly,
            CatCoefficients.Default(),
            DateTimeOffset.UtcNow,
            new CatStateSnapshot(health, 50, 50, deathTime),
            new Position(0, 0));

    [Fact]
    public async Task GetActiveCatsAsync_OnlyReturnsLivingCats()
    {
        var owner = CreateUser();
        await _dbContext.Users.AddAsync(owner);
        await _dbContext.SaveChangesAsync();

        var aliveCat1 = CreateCat(owner.Id, "AliveCat1", 100, default);
        var deadCat = CreateCat(owner.Id, "DeadCat", 0, DateTimeOffset.UtcNow.AddHours(-1));
        var aliveCat2 = CreateCat(owner.Id, "AliveCat2", 80, DateTimeOffset.UtcNow.AddDays(2));

        await _repository.AddAsync(aliveCat1);
        await _repository.AddAsync(deadCat);
        await _repository.AddAsync(aliveCat2);
        await _dbContext.SaveChangesAsync();

        var activeCats = await _repository.GetActiveCatsAsync();

        activeCats.Should().HaveCount(2);
        activeCats.Select(c => c.Name).Should().Contain(["AliveCat1", "AliveCat2"]);
        activeCats.Select(c => c.Name).Should().NotContain("DeadCat");
    }

    [Fact]
    public async Task GetActiveCatsAsync_AppliesLimitAndOffsetPagination()
    {
        var owner = CreateUser();
        await _dbContext.Users.AddAsync(owner);
        await _dbContext.SaveChangesAsync();

        for (int i = 1; i <= 5; i++)
        {
            await _repository.AddAsync(CreateCat(owner.Id, $"Cat_{i}", 100, default));
        }
        await _dbContext.SaveChangesAsync();

        var page = await _repository.GetActiveCatsAsync(limit: 2, offset: 1);
        page.Should().HaveCount(2);

        var allActive = await _repository.GetActiveCatsAsync();
        allActive.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetActiveCatsAsync_FiltersDeathTimeBeforeApplyingPagination()
    {
        var owner = CreateUser();
        await _dbContext.Users.AddAsync(owner);
        await _dbContext.SaveChangesAsync();

        var cats = new[]
        {
            CreateCat(owner.Id, "Alive_1", 100, default, Guid.Parse("00000000-0000-0000-0000-000000000001")),
            CreateCat(owner.Id, "Dead_1", 100, DateTimeOffset.UtcNow.AddHours(-1), Guid.Parse("00000000-0000-0000-0000-000000000002")),
            CreateCat(owner.Id, "Alive_2", 100, default, Guid.Parse("00000000-0000-0000-0000-000000000003")),
            CreateCat(owner.Id, "Alive_3", 100, default, Guid.Parse("00000000-0000-0000-0000-000000000004")),
            CreateCat(owner.Id, "Dead_2", 100, DateTimeOffset.UtcNow.AddHours(-1), Guid.Parse("00000000-0000-0000-0000-000000000005")),
            CreateCat(owner.Id, "Alive_4", 100, default, Guid.Parse("00000000-0000-0000-0000-000000000006"))
        };

        foreach (var cat in cats)
        {
            await _repository.AddAsync(cat);
        }
        await _dbContext.SaveChangesAsync();

        var secondCatPage = await _repository.GetActiveCatsAsync(limit: 2, offset: 1);
        secondCatPage.Should().HaveCount(2);
        secondCatPage.Select(cat => cat.Id).Should().Equal(cats[2].Id, cats[3].Id);

        var firstFullPage = await _repository.GetActiveCatsAsync(limit: 2, offset: 0);
        var secondFullPage = await _repository.GetActiveCatsAsync(limit: 2, offset: 2);
        firstFullPage.Should().HaveCount(2);
        secondFullPage.Should().HaveCount(2);
        firstFullPage.Select(cat => cat.Id).Should().NotIntersectWith(secondFullPage.Select(cat => cat.Id));
    }
}
