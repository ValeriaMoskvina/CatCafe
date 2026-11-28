using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CatCafe.Contracts.Events;
using CatCafe.E2E.Tests.Fixtures;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ContractMovementDto = CatCafe.Contracts.Models.CatMovementDto;
using ServerStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.E2E.Tests;

[Collection("E2E")]
public sealed class CrossServiceMessagingEndToEndTests
{
    private readonly E2EEnvironmentFixture _env;

    public CrossServiceMessagingEndToEndTests(E2EEnvironmentFixture env)
    {
        _env = env;
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return;
            await Task.Delay(100);
        }
    }

    private async Task<(HttpClient Client, AuthResponse Auth)> RegisterAndAuthenticateAsync()
    {
        var client = _env.ServerFactory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest($"e2e_{suffix}", $"e2e_{suffix}@catcafe.local", "StrongP@ss123!"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task CreateCat_PropagatesThroughPostgresOutboxRabbitMqBrainWorkerAndSignalR()
    {
        var (client, auth) = await RegisterAndAuthenticateAsync();
        await using var hub = _env.CreateSignalRConnection(auth.Token);

        var createdEvents = new ConcurrentBag<CatDto>();
        var movedEvents = new ConcurrentBag<ContractMovementDto>();
        var stateEvents = new ConcurrentBag<(Guid CatId, ServerStateDto State)>();

        hub.On<CatDto>("CatCreated", dto => createdEvents.Add(dto));
        hub.On<ContractMovementDto>("CatMoved", dto => movedEvents.Add(dto));
        hub.On<Guid, ServerStateDto>("CatStateUpdated", (id, state) => stateEvents.Add((id, state)));

        await hub.StartAsync();
        await hub.InvokeAsync("JoinCafe");

        var createResponse = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "E2EBarsik",
            Gender.Male,
            CatBreed.British,
            CoatColor.Orange,
            CharacterType.Friendly));

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdCat = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        await WaitUntilAsync(
            () => createdEvents.Any(c => c.Id == createdCat.Id) &&
                  movedEvents.Any(m => m.CatId == createdCat.Id) &&
                  stateEvents.Any(s => s.CatId == createdCat.Id),
            TimeSpan.FromSeconds(20));

        createdEvents.Should().Contain(c => c.Id == createdCat.Id && c.Movement.StartPosition.X == 10f && c.Movement.StartPosition.Y == 10f);
        movedEvents.Should().Contain(m => m.CatId == createdCat.Id);
        stateEvents.Should().Contain(s => s.CatId == createdCat.Id && s.State.Health == 100);
        _env.VitalsEngine.TryGetCat(createdCat.Id, out _).Should().BeTrue();
    }

    [Fact]
    public async Task FeedCat_PropagatesThroughPostgresOutboxRabbitMqBrainWorkerAndSignalR()
    {
        var (client, auth) = await RegisterAndAuthenticateAsync();
        await using var hub = _env.CreateSignalRConnection(auth.Token);

        var fedEvents = new ConcurrentBag<Guid>();
        var actionEvents = new ConcurrentBag<CatActionDto>();
        var stateEvents = new ConcurrentBag<(Guid CatId, ServerStateDto State)>();

        hub.On<Guid, Guid>("CatFed", (catId, _) => fedEvents.Add(catId));
        hub.On<CatActionDto>("CatActionStarted", dto => actionEvents.Add(dto));
        hub.On<Guid, ServerStateDto>("CatStateUpdated", (id, state) => stateEvents.Add((id, state)));

        await hub.StartAsync();
        await hub.InvokeAsync("JoinCafe");

        var createResponse = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "HungryE2E",
            Gender.Female,
            CatBreed.Siamese,
            CoatColor.Siamese,
            CharacterType.Friendly));

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var cat = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        await WaitUntilAsync(() => _env.VitalsEngine.TryGetCat(cat.Id, out _), TimeSpan.FromSeconds(15));

        await _env.VitalsEngine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            cat.Id,
            Guid.NewGuid(),
            "TestSetup",
            0,
            80,
            -40,
            DateTimeOffset.UtcNow));

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var scope = _env.ServerFactory.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
                var dbCat = await db.Cats.FirstAsync(c => c.Id == cat.Id);
                dbCat.UpdateState(new CatStateSnapshot(100, 80, 60));
                await db.SaveChangesAsync();
                break;
            }
            catch (DbUpdateConcurrencyException) when (attempt < 2)
            {
            }
        }

        var feedResponse = await client.PostAsync($"/api/v1/cats/{cat.Id}/feed", null);
        feedResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        await WaitUntilAsync(
            () => fedEvents.Contains(cat.Id) &&
                  actionEvents.Any(a => a.ActorCatId == cat.Id && a.Action == "Eat") &&
                  stateEvents.Any(s => s.CatId == cat.Id && s.State.Hunger < 80),
            TimeSpan.FromSeconds(20));

        _env.VitalsEngine.TryGetCat(cat.Id, out var workerCat).Should().BeTrue();
        workerCat!.Hunger.Should().BeLessThan(80);
    }

    [Fact]
    public async Task CatDeathInWorker_PropagatesThroughRabbitMqToServerDbAndSignalR()
    {
        var (client, auth) = await RegisterAndAuthenticateAsync();
        await using var hub = _env.CreateSignalRConnection(auth.Token);

        var diedEvents = new ConcurrentBag<Guid>();
        hub.On<Guid>("CatDied", catId => diedEvents.Add(catId));

        await hub.StartAsync();
        await hub.InvokeAsync("JoinCafe");

        var createResponse = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest(
            "MortalE2E",
            Gender.Male,
            CatBreed.Yard,
            CoatColor.Black,
            CharacterType.Normal));

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var cat = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        await WaitUntilAsync(() => _env.VitalsEngine.TryGetCat(cat.Id, out _), TimeSpan.FromSeconds(15));

        await _env.VitalsEngine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            cat.Id,
            Guid.NewGuid(),
            "LethalTestDamage",
            -100,
            0,
            0,
            DateTimeOffset.UtcNow));

        await WaitUntilAsync(
            () => diedEvents.Contains(cat.Id),
            TimeSpan.FromSeconds(20));

        using var verifyScope = _env.ServerFactory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
        var deadCat = await db.Cats.AsNoTracking().FirstAsync(c => c.Id == cat.Id);
        deadCat.IsAlive.Should().BeFalse();
        deadCat.State.Health.Should().Be(0);
    }
}
