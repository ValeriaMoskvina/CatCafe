using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

public class CatsAndCafeEndpointsTests : IClassFixture<CatCafeWebApplicationFactory>
{
    private readonly CatCafeWebApplicationFactory _factory;

    public CatsAndCafeEndpointsTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var registerRequest = new RegisterUserRequest(
            $"user_{uniqueSuffix}",
            $"user_{uniqueSuffix}@example.com",
            "Password123!");

        var registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();
        auth!.Token.Should().NotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    private async Task<CatDto> CreateCatAsync(
        HttpClient client,
        string name = "Whiskers",
        Gender gender = Gender.Male,
        CatBreed breed = CatBreed.BritishShorthair,
        CoatColor coatColor = CoatColor.White,
        CharacterType character = CharacterType.Friendly)
    {
        var request = new CreateCatRequest(name, gender, breed, coatColor, character);
        var response = await client.PostAsJsonAsync("/api/v1/cats", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var cat = await response.Content.ReadFromJsonAsync<CatDto>();
        cat.Should().NotBeNull();
        return cat!;
    }

    [Fact]
    public async Task GetCafeMap_Returns200Ok_WithDefaultMap()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/cafe/map");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var map = await response.Content.ReadFromJsonAsync<CafeMapDto>();
        map.Should().NotBeNull();
        map!.Width.Should().Be(100f);
        map.Height.Should().Be(100f);
        map.EntrancePosition.Should().NotBeNull();
    }

    [Fact]
    public async Task GetActiveCafeCats_Returns200Ok()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/cafe/cats");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cats = await response.Content.ReadFromJsonAsync<List<CatDto>>();
        cats.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateCat_WithoutAuthorization_Returns401Unauthorized()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new CreateCatRequest(
            "UnauthorizedCat",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCat_WithValidData_Returns201CreatedAndCatDto()
    {
        // Arrange
        var (client, auth) = await CreateAuthenticatedClientAsync();
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var cat = await response.Content.ReadFromJsonAsync<CatDto>();
        cat.Should().NotBeNull();
        cat!.Name.Should().Be("Whiskers");
        cat.OwnerId.Should().Be(auth.UserId);
        cat.IsAlive.Should().BeTrue();
        cat.State.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateCat_WithInvalidData_Returns400BadRequest()
    {
        // Arrange
        var (client, _) = await CreateAuthenticatedClientAsync();
        var request = new CreateCatRequest(
            "",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCat_WhenLimitExceeded_Returns409Conflict()
    {
        // Arrange
        var (client, _) = await CreateAuthenticatedClientAsync();

        // Create 3 cats successfully
        for (int i = 1; i <= 3; i++)
        {
            var createResponse = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
                $"Cat_{i}",
                Gender.Female,
                CatBreed.MaineCoon,
                CoatColor.Black,
                CharacterType.Normal));
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        // Act: Attempt to create 4th cat
        var response = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "Cat_4",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.Orange,
            CharacterType.Friendly));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetCatById_WhenExists_Returns200Ok()
    {
        // Arrange
        var (client, _) = await CreateAuthenticatedClientAsync();
        var createdCat = await CreateCatAsync(client, "TargetCat");

        var anonymousClient = _factory.CreateClient();

        // Act
        var response = await anonymousClient.GetAsync($"/api/v1/cats/{createdCat.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cat = await response.Content.ReadFromJsonAsync<CatDto>();
        cat.Should().NotBeNull();
        cat!.Id.Should().Be(createdCat.Id);
        cat.Name.Should().Be(createdCat.Name);
    }

    [Fact]
    public async Task GetCatById_WhenNotExists_Returns404NotFound()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/v1/cats/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetMyCats_ReturnsUserCats()
    {
        // Arrange
        var (client, auth) = await CreateAuthenticatedClientAsync();
        var cat1 = await CreateCatAsync(client, "MyCat1");
        var cat2 = await CreateCatAsync(client, "MyCat2");

        // Act
        var response = await client.GetAsync("/api/v1/cats/my");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cats = await response.Content.ReadFromJsonAsync<List<CatDto>>();
        cats.Should().NotBeNull();
        cats!.Should().HaveCount(2);
        cats!.Select(c => c.Id).Should().Contain(new[] { cat1.Id, cat2.Id });
        cats.Should().OnlyContain(c => c.OwnerId == auth.UserId);
    }

    [Fact]
    public async Task FeedCat_WhenAuthenticated_Returns200Ok()
    {
        // Arrange
        var (client, _) = await CreateAuthenticatedClientAsync();
        var cat = await CreateCatAsync(client, "HungryCat");

        // In Cat entity, feeding requires Hunger >= 10. Newly created cats start with hunger = 0.
        // Update the cat state in database to simulate hunger.
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var dbCat = await dbContext.Cats.FindAsync(cat.Id);
            dbCat.Should().NotBeNull();
            dbCat!.UpdateState(new CatStateSnapshot(health: 100, hunger: 50, happiness: 50));
            await dbContext.SaveChangesAsync();
        }

        // Act
        var response = await client.PostAsync($"/api/v1/cats/{cat.Id}/feed", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PetCat_WhenAuthenticated_Returns200Ok()
    {
        // Arrange
        var (client, _) = await CreateAuthenticatedClientAsync();
        var cat = await CreateCatAsync(client, "PettedCat");

        // Act
        var response = await client.PostAsync($"/api/v1/cats/{cat.Id}/pet", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
