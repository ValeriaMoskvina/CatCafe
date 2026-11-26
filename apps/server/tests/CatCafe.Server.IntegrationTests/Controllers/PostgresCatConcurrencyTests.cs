using System.Net;
using System.Net.Http.Json;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Repositories;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.IntegrationTests.Controllers;

public sealed class PostgresCatConcurrencyTests : IClassFixture<PostgresContainerFixture>
{
    private readonly PostgresContainerFixture _postgres;

    public PostgresCatConcurrencyTests(PostgresContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task CreateCat_ConcurrentHttpRequestsFor3rdAnd4thCat_Returns409AndPersistsAtMost3AliveCats()
    {
        await using var factory = new PostgresWebApplicationFactory(_postgres.ConnectionString);
        var (userId, token) = await RegisterUserAndSeedTwoCatsAsync(factory, "burst");

        const int parallelRequests = 5;
        using var startGate = new ManualResetEventSlim(false);

        var tasks = Enumerable.Range(3, parallelRequests).Select(index => Task.Run(async () =>
        {
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var payload = new CreateCatRequest(
                $"ConcurrentCat_{index}",
                Gender.Female,
                CatBreed.BritishShorthair,
                CoatColor.Orange,
                CharacterType.Friendly);

            startGate.Wait(TimeSpan.FromSeconds(5));
            return await client.PostAsJsonAsync("/api/v1/cats", payload);
        })).ToArray();

        startGate.Set();
        var responses = await Task.WhenAll(tasks);

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1,
            "only the 3rd cat should be created when 2 alive cats already exist");
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(parallelRequests - 1,
            "all competing 4th+ cat requests must fail with 409 Conflict ProblemDetails");

        foreach (var conflictResponse in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            var problem = await conflictResponse.Content.ReadFromJsonAsync<ProblemDetails>();
            problem.Should().NotBeNull();
            problem!.Status.Should().Be((int)HttpStatusCode.Conflict);
        }

        using var verifyScope = factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
        var aliveCatsCount = await db.Cats
            .CountAsync(c => c.OwnerId == userId && c.State.Health > 0);
        aliveCatsCount.Should().Be(3, "PostgreSQL must never contain more than 3 alive cats for the user");

        var createdOutboxPayloads = await db.OutboxMessages
            .Where(m => m.Type == "CatCreatedDomainEvent")
            .Select(m => m.Content)
            .ToListAsync();
        createdOutboxPayloads.Count(content => content.Contains(userId.ToString(), StringComparison.OrdinalIgnoreCase))
            .Should().Be(3, "rolled-back 4th+ cat transactions must not leak outbox events");
    }

    [Fact]
    public async Task CreateCat_DeterministicXminOverlap_TwoRequestsRead2CatsWithSameXmin_PostgresRejects4thWith409()
    {
        var barrier = new TwoRequestReadBarrier();

        await using var factory = new PostgresWebApplicationFactory(
            _postgres.ConnectionString,
            services =>
            {
                var existing = services.Where(d => d.ServiceType == typeof(IUserRepository)).ToList();
                foreach (var descriptor in existing)
                {
                    services.Remove(descriptor);
                }

                services.AddScoped<UserRepository>();
                services.AddScoped<IUserRepository>(sp =>
                    new BarrierDecoratedUserRepository(sp.GetRequiredService<UserRepository>(), barrier));
            });

        var (userId, token) = await RegisterUserAndSeedTwoCatsAsync(factory, "xmin_overlap");

        uint xminBeforeRace;
        using (var preScope = factory.Services.CreateScope())
        {
            var db = preScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == userId);
            xminBeforeRace = user.Version;
        }

        barrier.EnableForOwner(userId);

        using var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        using var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var req3 = new CreateCatRequest("RaceCat3", Gender.Male, CatBreed.MaineCoon, CoatColor.Grey, CharacterType.Normal);
        var req4 = new CreateCatRequest("RaceCat4", Gender.Female, CatBreed.Siamese, CoatColor.White, CharacterType.Friendly);

        var responses = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/v1/cats", req3),
            clientB.PostAsJsonAsync("/api/v1/cats", req4));

        responses.Select(r => r.StatusCode).Should().BeEquivalentTo(
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict },
            "both requests passed CanAddCat(3) with the same xmin, so PostgreSQL xmin must reject the loser with DbUpdateConcurrencyException -> 409 Conflict");

        var conflictResponse = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
        var problem = await conflictResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Status.Should().Be((int)HttpStatusCode.Conflict);
        problem.Title.Should().Be("Concurrency Conflict");

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();

        var userAfterRace = await verifyDb.Users.AsNoTracking().FirstAsync(u => u.Id == userId);
        userAfterRace.Version.Should().NotBe(xminBeforeRace, "PostgreSQL xmin must advance when the 3rd cat updates the owner row");

        var aliveCatsCount = await verifyDb.Cats.CountAsync(c => c.OwnerId == userId && c.State.Health > 0);
        aliveCatsCount.Should().Be(3);
    }

    private static async Task<(Guid UserId, string Token)> RegisterUserAndSeedTwoCatsAsync(
        PostgresWebApplicationFactory factory,
        string prefix)
    {
        using var client = factory.CreateClient();
        var unique = Guid.NewGuid().ToString("N")[..8];
        var registerResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest($"{prefix}_{unique}", $"{prefix}_{unique}@catcafe.local", "Password123!"));

        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = (await registerResponse.Content.ReadFromJsonAsync<AuthResponse>())!;

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.Token);

        for (var i = 1; i <= 2; i++)
        {
            var createResponse = await client.PostAsJsonAsync(
                "/api/v1/cats",
                new CreateCatRequest($"SeedCat_{i}", Gender.Male, CatBreed.BritishShorthair, CoatColor.Black, CharacterType.Normal));
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return (auth.UserId, auth.Token);
    }

    private sealed class TwoRequestReadBarrier
    {
        private Guid? _targetOwnerId;
        private int _arrived;
        private readonly TaskCompletionSource _bothReadTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void EnableForOwner(Guid ownerId) => _targetOwnerId = ownerId;

        public async Task WaitForPeerAfterReadAsync(Guid ownerId, CancellationToken ct)
        {
            if (_targetOwnerId != ownerId)
            {
                return;
            }

            if (Interlocked.Increment(ref _arrived) >= 2)
            {
                _bothReadTcs.TrySetResult();
            }

            await _bothReadTcs.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
        }
    }

    private sealed class BarrierDecoratedUserRepository(UserRepository inner, TwoRequestReadBarrier barrier) : IUserRepository
    {
        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var user = await inner.GetByIdAsync(id, cancellationToken);
            if (user != null)
            {
                await barrier.WaitForPeerAfterReadAsync(id, cancellationToken);
            }
            return user;
        }

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            inner.GetByEmailAsync(email, cancellationToken);

        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            inner.AddAsync(user, cancellationToken);

        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) =>
            inner.UpdateAsync(user, cancellationToken);
    }
}
