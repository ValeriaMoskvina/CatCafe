using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatCafe.Server.UnitTests.Persistence;

public class CatRepositoryTests : IDisposable
{
    private class TestCatCafeDbContext : CatCafeDbContext
    {
        public TestCatCafeDbContext(DbContextOptions<CatCafeDbContext> options) : base(options) { }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            base.ConfigureConventions(configurationBuilder);
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<long>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>(b =>
            {
                b.Property(u => u.Version).HasDefaultValue(0u).ValueGeneratedOnAdd();
            });
            modelBuilder.Entity<Cat>(b =>
            {
                b.Property<uint>("xmin").HasDefaultValue(0u).ValueGeneratedOnAdd();
            });
        }
    }

    private readonly SqliteConnection _connection;
    private readonly CatCafeDbContext _dbContext;
    private readonly CatRepository _repository;

    public CatRepositoryTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new TestCatCafeDbContext(options);
        _dbContext.Database.EnsureCreated();

        _repository = new CatRepository(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private static User CreateUser()
    {
        return new User(Guid.NewGuid(), "TestOwner", "owner@catcafe.local", "hash123");
    }

    private static Cat CreateCat(Guid ownerId, string name, int health, DateTimeOffset deathTime)
    {
        return new Cat(
            Guid.NewGuid(),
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
    }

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
            var cat = CreateCat(owner.Id, $"Cat_{i}", 100, default);
            await _repository.AddAsync(cat);
        }
        await _dbContext.SaveChangesAsync();

        var paginatedCats = await _repository.GetActiveCatsAsync(limit: 2, offset: 1);

        paginatedCats.Should().HaveCount(2);
    }
}
