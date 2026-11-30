using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

[Collection("ServerIntegration")]
public class AuditPersistenceTests
{
    private readonly CatCafeWebApplicationFactory _factory;

    public AuditPersistenceTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient client, AuthResponse auth)> RegisterAndAuthenticateUserAsync(string prefix = "audit")
    {
        var client = _factory.CreateClient();
        var email = $"{prefix}_{Guid.NewGuid():N}@catcafe.com";
        var regRequest = new RegisterUserRequest(prefix, email, "StrongP@ss123!");
        var regResponse = await client.PostAsJsonAsync("/api/v1/auth/register", regRequest);
        regResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = (await regResponse.Content.ReadFromJsonAsync<AuthResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task GetCurrentUser_Returns200Ok_AndReflectsDatabaseState()
    {

        var (client, auth) = await RegisterAndAuthenticateUserAsync("user_me");

        var response = await client.GetAsync("/api/v1/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var userDto = await response.Content.ReadFromJsonAsync<UserDto>();
        userDto.Should().NotBeNull();
        userDto!.Id.Should().Be(auth.UserId);
        userDto.Email.Should().Be(auth.Email);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
        var dbUser = await db.Users.FirstOrDefaultAsync(u => u.Id == auth.UserId);
        dbUser.Should().NotBeNull();
        dbUser!.Email.Should().Be(auth.Email);
    }

    [Fact]
    public async Task CreateCat_PersistsCatAndOutboxMessageToDatabase()
    {

        var (client, auth) = await RegisterAndAuthenticateUserAsync("cat_persist");
        var createRequest = new CreateCatRequest("AuditBarsik", Gender.Male, CatBreed.BritishShorthair, CoatColor.Orange, CharacterType.Friendly);

        var response = await client.PostAsJsonAsync("/api/v1/cats", createRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var catDto = await response.Content.ReadFromJsonAsync<CatDto>();
        catDto.Should().NotBeNull();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
        var dbCat = await db.Cats.FirstOrDefaultAsync(c => c.Id == catDto!.Id);
        dbCat.Should().NotBeNull();
        dbCat!.Name.Should().Be("AuditBarsik");
        dbCat.OwnerId.Should().Be(auth.UserId);

        var createdMessages = await db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.Type == "CatCreatedDomainEvent")
            .ToListAsync();
        var outboxMessage = createdMessages.FirstOrDefault(m => m.Content.Contains(catDto!.Id.ToString()));
        outboxMessage.Should().NotBeNull();

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            await db.Entry(outboxMessage!).ReloadAsync();
            if (outboxMessage!.Status == OutboxStatus.Completed)
            {
                break;
            }
            await Task.Delay(100);
        }

        outboxMessage!.Status.Should().Be(OutboxStatus.Completed);
        outboxMessage.ProcessedOnUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task FeedCat_UpdatesDatabaseState_AndCreatesOutboxMessage()
    {

        var (client, auth) = await RegisterAndAuthenticateUserAsync("cat_feed");
        var createRequest = new CreateCatRequest("FeedBarsik", Gender.Male, CatBreed.BritishShorthair, CoatColor.Black, CharacterType.Friendly);
        var createResponse = await client.PostAsJsonAsync("/api/v1/cats", createRequest);
        var catDto = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var cat = await db.Cats.FirstAsync(c => c.Id == catDto.Id);
            cat.UpdateState(new CatCafe.Server.Domain.Cats.ValueObjects.CatStateSnapshot(100, 80, 50, default));
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsync($"/api/v1/cats/{catDto.Id}/feed", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var updatedCat = await db.Cats.FirstAsync(c => c.Id == catDto.Id);
            updatedCat.State.Hunger.Should().BeLessThan(80, "Hunger should be decreased in database");
            updatedCat.LastInteractedAtUtc.Should().NotBeNull("Interaction timestamp should be saved in DB");

            var fedMessages = await db.OutboxMessages
                .AsNoTracking()
                .Where(m => m.Type == "CatFedDomainEvent")
                .ToListAsync();
            var outboxMessage = fedMessages.FirstOrDefault(m => m.Content.Contains(catDto.Id.ToString()));
            outboxMessage.Should().NotBeNull("CatFedDomainEvent should be persisted in outbox table");
        }
    }

    [Fact]
    public async Task FeedCat_ByNonOwner_Returns403Forbidden()
    {

        var (clientA, authA) = await RegisterAndAuthenticateUserAsync("user_a");
        var createResponse = await clientA.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest("CatA", Gender.Female, CatBreed.MaineCoon, CoatColor.White, CharacterType.Friendly));
        var catDto = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        var (clientB, _) = await RegisterAndAuthenticateUserAsync("user_b");

        var response = await clientB.PostAsync($"/api/v1/cats/{catDto.Id}/feed", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Title.Should().Be("Cat.NotOwner");
    }

    [Fact]
    public async Task FeedCat_WithinCooldown_Returns429TooManyRequests()
    {

        var (client, auth) = await RegisterAndAuthenticateUserAsync("cat_cooldown");
        var createResponse = await client.PostAsJsonAsync("/api/v1/cats", new CreateCatRequest("CooldownCat", Gender.Male, CatBreed.BritishShorthair, CoatColor.Grey, CharacterType.Friendly));
        var catDto = (await createResponse.Content.ReadFromJsonAsync<CatDto>())!;

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var cat = await db.Cats.FirstAsync(c => c.Id == catDto.Id);
            cat.UpdateState(new CatCafe.Server.Domain.Cats.ValueObjects.CatStateSnapshot(100, 90, 50, default));
            await db.SaveChangesAsync();
        }

        var firstResponse = await client.PostAsync($"/api/v1/cats/{catDto.Id}/feed", null);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondResponse = await client.PostAsync($"/api/v1/cats/{catDto.Id}/feed", null);

        secondResponse.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var problem = await secondResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Title.Should().Be("Cat.InteractionCooldown");
    }

    [Fact]
    public async Task RabbitMqTrajectoryEvent_ConsumedByServer_UpdatesDatabaseViaRealBroker()
    {
        using var client = _factory.CreateClient();
        var catId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var user = new CatCafe.Server.Domain.Users.User(ownerId, "AuditConsumerUser", $"consumer_{Guid.NewGuid():N}@catcafe.com", "hash");
            db.Users.Add(user);

            var cat = new CatCafe.Server.Domain.Cats.Cat(
                catId,
                ownerId,
                "ConsumerAuditCat",
                Gender.Male,
                CoatColor.Black,
                CatBreed.MaineCoon,
                CatCafe.Server.Domain.Cats.ValueObjects.CatCharacter.Friendly,
                CatCafe.Server.Domain.Cats.ValueObjects.CatCoefficients.Default(),
                DateTimeOffset.UtcNow,
                new CatCafe.Server.Domain.Cats.ValueObjects.CatStateSnapshot(100, 50, 50, default),
                new CatCafe.Server.Domain.Cats.ValueObjects.Position(0, 0));

            db.Cats.Add(cat);
            await db.SaveChangesAsync();
        }

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 10,
            Action: "Walk",
            StartPosition: new PositionDto(0, 0),
            TargetPosition: new PositionDto(25, 25),
            Speed: 3.0f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        await _factory.PublishToExchangeAsync(eventMessage, EventRoutingKeys.CatTrajectoryChanged);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        CatCafe.Server.Domain.Cats.Cat? catInDb = null;
        while (DateTime.UtcNow < deadline)
        {
            using var verifyScope = _factory.Services.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            catInDb = await db.Cats.AsNoTracking().FirstAsync(c => c.Id == catId);
            if (catInDb.Movement.MovementVersion == 10)
            {
                break;
            }
            await Task.Delay(100);
        }

        catInDb.Should().NotBeNull();
        catInDb!.Movement.MovementVersion.Should().Be(10);
        catInDb.Movement.StartPosition.X.Should().Be(0);
        catInDb.Movement.StartPosition.Y.Should().Be(0);
        catInDb.Movement.TargetPosition.X.Should().Be(25);
        catInDb.Movement.TargetPosition.Y.Should().Be(25);
        catInDb.Movement.Speed.Should().Be(3.0f);
    }

    [Fact]
    public async Task Cors_PreflightRequest_ReturnsOkWithAccessControlHeaders()
    {

        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/cats");
        request.Headers.Add("Origin", "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain("http://localhost:3000");
        response.Headers.Contains("Access-Control-Allow-Credentials").Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Credentials").Should().Contain("true");
    }

    [Fact]
    public async Task Cors_ActualRequest_ReturnsAccessControlHeaders()
    {

        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "http://localhost:3000");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain("http://localhost:3000");
        response.Headers.Contains("Access-Control-Allow-Credentials").Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Credentials").Should().Contain("true");
    }

    [Fact]
    public async Task OutboxMessage_DeadLetterMechanism_WorksWithDatabase()
    {
        var msgId = Guid.NewGuid();

        using (var setupScope = _factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var outboxMessage = new CatCafe.Server.Infrastructure.Persistence.Outbox.OutboxMessage
            {
                Id = msgId,
                Type = "TestPoisonPillEvent",
                Content = "{}",
                OccurredOnUtc = DateTimeOffset.UtcNow
            };
            db.OutboxMessages.Add(outboxMessage);
            await db.SaveChangesAsync();
        }

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var saved = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
            saved.RetryCount.Should().Be(0);
            saved.IsDeadLetter.Should().BeFalse();

            saved.RetryCount = 5;
            saved.IsDeadLetter = true;
            saved.Error = "Simulated delivery failure";
            await db.SaveChangesAsync();
        }

        using (var queryScope = _factory.Services.CreateScope())
        {
            var db = queryScope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
            var pendingMessages = await db.OutboxMessages
                .Where(m => m.ProcessedOnUtc == null && m.Status != OutboxStatus.DeadLetter)
                .ToListAsync();

            pendingMessages.Should().NotContain(m => m.Id == msgId, "Dead-lettered messages must be excluded from pending queue");
        }
    }

    [Fact]
    public async Task CreateCat_WithFrontendDefaultValues_BritishAndOrange_Returns201Created()
    {

        var (client, _) = await RegisterAndAuthenticateUserAsync("frontend_cat");
        var frontendPayload = new
        {
            name = "BarsikFromFrontend",
            gender = "Male",
            breed = "British",
            coatColor = "Orange",
            character = "Normal"
        };

        var response = await client.PostAsJsonAsync("/api/v1/cats", frontendPayload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var catDto = await response.Content.ReadFromJsonAsync<CatDto>();
        catDto.Should().NotBeNull();
        catDto!.Breed.Should().Be("British");
        catDto.CoatColor.Should().Be("Orange");
        catDto.Character.Should().Be("Normal");
    }
}
