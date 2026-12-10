using System.Diagnostics;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CatCafe.Server.IntegrationTests.Persistence;

[Collection("ServerIntegration")]
public class OutboxSaveChangesInterceptorIntegrationTests : IAsyncLifetime
{
    private readonly string _connectionString;
    private CatCafeDbContext _dbContext = null!;

    public OutboxSaveChangesInterceptorIntegrationTests(CatCafeWebApplicationFactory factory)
    {
        var csBuilder = new NpgsqlConnectionStringBuilder(factory.PostgresConnectionString)
        {
            Database = $"catcafe_interceptor_{Guid.NewGuid():N}"
        };
        _connectionString = csBuilder.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        var interceptor = new OutboxSaveChangesInterceptor();
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseNpgsql(_connectionString)
            .AddInterceptors(interceptor)
            .Options;

        _dbContext = new CatCafeDbContext(options);
        await _dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }
    }

    private async Task<Cat> CreateAndStageOwnerWithCatAsync()
    {
        var owner = new User(Guid.NewGuid(), "InterceptorUser", $"user_{Guid.NewGuid():N}@catcafe.local", "hash");
        await _dbContext.Users.AddAsync(owner);

        var cat = new Cat(
            id: Guid.NewGuid(),
            ownerId: owner.Id,
            name: "Barsik",
            gender: Gender.Male,
            color: CoatColor.Orange,
            breed: CatBreed.BritishShorthair,
            character: CatCharacter.FromType(CharacterType.Normal),
            coefficients: CatCoefficients.Default(),
            birthday: DateTimeOffset.UtcNow.AddYears(-1),
            initialState: CatStateSnapshot.Initial(),
            initialPosition: new Position(10f, 10f));

        cat.UpdateState(new CatStateSnapshot(health: 80, hunger: 50, happiness: 50));
        cat.Feed(cat.OwnerId);
        await _dbContext.Cats.AddAsync(cat);
        return cat;
    }

    [Fact]
    public async Task SaveChangesAsync_WhenDomainEventOccursAndActivityActive_CapturesTraceContextInPostgresOutbox()
    {
        var activitySource = new ActivitySource("Test.Postgres.Interceptor");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestOperation");
        activity?.SetBaggage("correlation_id", "my-correlation-id");

        await CreateAndStageOwnerWithCatAsync();
        await _dbContext.SaveChangesAsync();

        var outboxMessages = await _dbContext.OutboxMessages.AsNoTracking().ToListAsync();
        outboxMessages.Should().HaveCount(2);
        outboxMessages.Select(m => m.Type).Should().BeEquivalentTo("CatCreatedDomainEvent", "CatFedDomainEvent");
        outboxMessages.Should().AllSatisfy(m =>
        {
            m.TraceParent.Should().Be(activity!.Id);
            m.CorrelationId.Should().Be("my-correlation-id");
        });

        var eventLogs = await _dbContext.EventLogs.AsNoTracking().ToListAsync();
        eventLogs.Should().HaveCount(3);
        eventLogs.Should().AllSatisfy(e =>
        {
            e.TraceId.Should().Be(activity!.TraceId.ToHexString());
            e.CorrelationId.Should().Be("my-correlation-id");
        });
    }

    [Fact]
    public async Task SaveChangesAsync_WhenNoActivityActive_LeavesTraceFieldsNull()
    {
        Activity.Current = null;
        CorrelationContext.Current = null;

        await CreateAndStageOwnerWithCatAsync();
        await _dbContext.SaveChangesAsync();

        var outboxMessage = await _dbContext.OutboxMessages.AsNoTracking().FirstOrDefaultAsync();
        outboxMessage.Should().NotBeNull();
        outboxMessage!.TraceParent.Should().BeNull();
        outboxMessage.TraceState.Should().BeNull();
        outboxMessage.CorrelationId.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_WhenNoActivityActiveButCorrelationContextSet_CapturesCorrelationId()
    {
        Activity.Current = null;
        CorrelationContext.Current = "unsampled-correlation-id";

        try
        {
            await CreateAndStageOwnerWithCatAsync();
            await _dbContext.SaveChangesAsync();

            var outboxMessage = await _dbContext.OutboxMessages.AsNoTracking().FirstOrDefaultAsync();
            outboxMessage.Should().NotBeNull();
            outboxMessage!.TraceParent.Should().BeNull();
            outboxMessage.CorrelationId.Should().Be("unsampled-correlation-id");
        }
        finally
        {
            CorrelationContext.Current = null;
        }
    }
}
