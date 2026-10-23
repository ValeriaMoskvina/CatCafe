using CatCafe.CatsWorker.Application.Contracts;
using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.CatsWorker.UnitTests.Mocks;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.CatsWorker.UnitTests;

public class HandleCatCreatedTests
{
    [Fact]
    public async Task HandleCatCreatedAsync_WithValidEvent_RegistersCatInEngine()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(1.3, 0.9, 1.1);
        var createdAt = DateTimeOffset.UtcNow;
        var @event = new CatCreatedIntegrationEvent(catId, Guid.NewGuid(), "Мурзик", coefficients, createdAt);

        await engine.HandleCatCreatedAsync(@event);

        Assert.Equal(1, engine.TrackedCatsCount);
        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(catId, vitals.Id);
        Assert.Equal(100.0, vitals.Health);
        Assert.Equal(0.0, vitals.Hunger);
        Assert.Equal(100.0, vitals.Happiness);
        Assert.Equal(coefficients, vitals.Coefficients);
        Assert.True(vitals.IsAlive);
    }

    [Fact]
    public async Task HandleCatCreatedAsync_WithNullEvent_ThrowsArgumentNullException()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);

        await Assert.ThrowsAsync<ArgumentNullException>(() => engine.HandleCatCreatedAsync(null!));
    }

    [Fact]
    public async Task HandleCatCreatedAsync_WhenCatAlreadyExists_DoesNotThrowAndMaintainsExisting()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var coefficients = new CatCoefficients(1.0, 1.0, 1.0);
        var createdAt = DateTimeOffset.UtcNow;
        var event1 = new CatCreatedIntegrationEvent(catId, Guid.NewGuid(), "Барсик", coefficients, createdAt);
        var event2 = new CatCreatedIntegrationEvent(catId, Guid.NewGuid(), "Барсик Клон", coefficients, createdAt);

        await engine.HandleCatCreatedAsync(event1);
        await engine.HandleCatCreatedAsync(event2);

        Assert.Equal(1, engine.TrackedCatsCount);
    }
}
