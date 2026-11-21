using System.Diagnostics;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatCafe.Server.UnitTests.Persistence;

public class OutboxSaveChangesInterceptorTests
{
    private static Cat CreateTestCat()
    {
        return new Cat(
            id: Guid.NewGuid(),
            ownerId: Guid.NewGuid(),
            name: "Barsik",
            gender: Gender.Male,
            color: CoatColor.Orange,
            breed: CatBreed.BritishShorthair,
            character: CatCharacter.FromType(CharacterType.Normal),
            coefficients: CatCoefficients.Default(),
            birthday: DateTimeOffset.UtcNow.AddYears(-1),
            initialState: CatStateSnapshot.Initial(),
            initialPosition: new Position(10f, 10f));
    }

    [Fact]
    public async Task SaveChangesAsync_WhenDomainEventOccursAndActivityActive_CapturesTraceContextInOutbox()
    {
        var interceptor = new OutboxSaveChangesInterceptor();
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        using var db = new CatCafeDbContext(options);

        var activitySource = new ActivitySource("Test.Source");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestOperation");
        activity?.SetBaggage("correlation_id", "my-correlation-id");

        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 80, hunger: 50, happiness: 50));
        cat.Feed(cat.OwnerId);

        db.Cats.Add(cat);
        await db.SaveChangesAsync();

        var outboxMessages = await db.OutboxMessages.ToListAsync();
        outboxMessages.Should().HaveCount(3);
        outboxMessages.Should().AllSatisfy(m =>
        {
            m.TraceParent.Should().Be(activity!.Id);
            m.CorrelationId.Should().Be("my-correlation-id");
        });
    }

    [Fact]
    public async Task SaveChangesAsync_WhenNoActivityActive_LeavesTraceFieldsNull()
    {
        var interceptor = new OutboxSaveChangesInterceptor();
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        using var db = new CatCafeDbContext(options);

        Activity.Current = null;

        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 80, hunger: 50, happiness: 50));
        cat.Feed(cat.OwnerId);

        db.Cats.Add(cat);
        await db.SaveChangesAsync();

        var outboxMessage = await db.OutboxMessages.FirstOrDefaultAsync();
        outboxMessage.Should().NotBeNull();
        outboxMessage!.TraceParent.Should().BeNull();
        outboxMessage.TraceState.Should().BeNull();
        outboxMessage.CorrelationId.Should().BeNull();
    }
}
