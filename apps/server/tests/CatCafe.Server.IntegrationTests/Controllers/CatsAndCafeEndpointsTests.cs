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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

[Collection("ServerIntegration")]
public class CatsAndCafeEndpointsTests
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

        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/cafe/map");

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

        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/cafe/cats");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cats = await response.Content.ReadFromJsonAsync<List<CatDto>>();
        cats.Should().NotBeNull();
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(1001, 0)]
    [InlineData(10, -1)]
    public async Task GetActiveCafeCats_WithInvalidPagination_Returns400ProblemDetails(int limit, int offset)
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/cafe/cats?limit={limit}&offset={offset}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Extensions.Should().ContainKey("traceId");
        problem.Extensions.Should().ContainKey("errors");
    }

    [Fact]
    public async Task CreateCat_WithoutAuthorization_Returns401Unauthorized()
    {

        var client = _factory.CreateClient();
        var request = new CreateCatRequest(
            "UnauthorizedCat",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCat_WithValidData_Returns201CreatedAndCatDto()
    {

        var (client, auth) = await CreateAuthenticatedClientAsync();
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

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

        var (client, _) = await CreateAuthenticatedClientAsync();
        var request = new CreateCatRequest(
            "",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var response = await client.PostAsJsonAsync("/api/v1/cats", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCat_WhenLimitExceeded_Returns409Conflict()
    {

        var (client, _) = await CreateAuthenticatedClientAsync();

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

        var response = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "Cat_4",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.Orange,
            CharacterType.Friendly));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetCatById_WhenExists_Returns200Ok()
    {

        var (client, _) = await CreateAuthenticatedClientAsync();
        var createdCat = await CreateCatAsync(client, "TargetCat");

        var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync($"/api/v1/cats/{createdCat.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cat = await response.Content.ReadFromJsonAsync<CatDto>();
        cat.Should().NotBeNull();
        cat!.Id.Should().Be(createdCat.Id);
        cat.Name.Should().Be(createdCat.Name);
    }

    [Fact]
    public async Task GetCatById_WhenNotExists_Returns404NotFound()
    {

        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/cats/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetMyCats_ReturnsUserCats()
    {

        var (client, auth) = await CreateAuthenticatedClientAsync();
        var cat1 = await CreateCatAsync(client, "MyCat1");
        var cat2 = await CreateCatAsync(client, "MyCat2");

        var response = await client.GetAsync("/api/v1/cats/my");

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

        var (client, _) = await CreateAuthenticatedClientAsync();
        var cat = await CreateCatAsync(client, "HungryCat");

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var dbCat = await dbContext.Cats.FindAsync(cat.Id);
            dbCat.Should().NotBeNull();
            dbCat!.UpdateState(new CatStateSnapshot(health: 100, hunger: 50, happiness: 50));
            await dbContext.SaveChangesAsync();
        }

        var response = await client.PostAsync($"/api/v1/cats/{cat.Id}/feed", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PetCat_WhenAuthenticated_Returns200Ok()
    {

        var (client, _) = await CreateAuthenticatedClientAsync();
        var cat = await CreateCatAsync(client, "PettedCat");

        var response = await client.PostAsync($"/api/v1/cats/{cat.Id}/pet", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PetCat_ByNonOwner_Returns403Forbidden()
    {
        var (ownerClient, _) = await CreateAuthenticatedClientAsync();
        var cat = await CreateCatAsync(ownerClient, "GuestPetCat");
        var (guestClient, _) = await CreateAuthenticatedClientAsync();

        var response = await guestClient.PostAsync($"/api/v1/cats/{cat.Id}/pet", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Title.Should().Be("Cat.NotOwner");
    }

    [Fact]
    public async Task CreateCat_ConcurrentRequestsAtLimit_NeverExceedsThreeCatsInPostgres()
    {
        var (client1, auth) = await CreateAuthenticatedClientAsync();
        var client2 = _factory.CreateAuthenticatedClient(auth.UserId, auth.Email, auth.Username);

        for (int i = 1; i <= 2; i++)
        {
            var seedResponse = await client1.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
                $"SeedCat_{i}",
                Gender.Male,
                CatBreed.BritishShorthair,
                CoatColor.Grey,
                CharacterType.Normal));
            seedResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var req1 = client1.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "RaceCat_A",
            Gender.Female,
            CatBreed.Siamese,
            CoatColor.White,
            CharacterType.Friendly));

        var req2 = client2.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "RaceCat_B",
            Gender.Male,
            CatBreed.MaineCoon,
            CoatColor.Black,
            CharacterType.Aggressive));

        var responses = await Task.WhenAll(req1, req2);

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(1);

        var myCatsResponse = await client1.GetAsync("/api/v1/cats/my");
        myCatsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var cats = await myCatsResponse.Content.ReadFromJsonAsync<List<CatDto>>();
        cats.Should().NotBeNull();
        cats!.Should().HaveCount(3);
    }

    [Fact]
    public async Task SyncCats_RequiresValidInternalApiKey()
    {
        var anonymousClient = _factory.CreateClient();
        var missingKeyResponse = await anonymousClient.PostAsync("/api/v1/cafe/sync-cats", null);
        missingKeyResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var wrongKeyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cafe/sync-cats");
        wrongKeyRequest.Headers.Add("X-Internal-Api-Key", "wrong-key");
        var wrongKeyResponse = await anonymousClient.SendAsync(wrongKeyRequest);
        wrongKeyResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var validKeyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cafe/sync-cats");
        validKeyRequest.Headers.Add("X-Internal-Api-Key", "test-internal-sync-key");
        var validResponse = await anonymousClient.SendAsync(validKeyRequest);
        validResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
