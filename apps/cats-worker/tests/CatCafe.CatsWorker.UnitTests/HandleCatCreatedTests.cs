using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.CatsWorker.UnitTests.Mocks;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.CatsWorker.UnitTests;

public class HandleCatCreatedTests
{
    [Fact]
    public async Task HandleCatCreatedAsync_WithValidEvent_RegistersCatInEngine()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var coefficientsDto = new CatCoefficientsDto(1.3f, 0.9f, 1.1f);
        var createdAt = DateTimeOffset.UtcNow;
        var @event = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Мурзик",
            "Дворовый",
            "Рыжий",
            "Кот",
            "Спокойный",
            coefficientsDto,
            new PositionDto(10f, 10f),
            createdAt
        );

        await engine.HandleCatCreatedAsync(@event);

        Assert.Equal(1, engine.TrackedCatsCount);
        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(catId, vitals.Id);
        Assert.Equal(100.0, vitals.Health);
        Assert.Equal(0.0, vitals.Hunger);
        Assert.Equal(100.0, vitals.Happiness);
        Assert.Equal(1.3, vitals.Coefficients.Tactility, precision: 2);
        Assert.Equal(0.9, vitals.Coefficients.Happiness, precision: 2);
        Assert.Equal(1.1, vitals.Coefficients.Satiety, precision: 2);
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
        var coefficientsDto = new CatCoefficientsDto(1.0f, 1.0f, 1.0f);
        var createdAt = DateTimeOffset.UtcNow;
        var event1 = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Барсик",
            "Британец",
            "Серый",
            "Кот",
            "Игривый",
            coefficientsDto,
            new PositionDto(10f, 10f),
            createdAt
        );
        var event2 = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Барсик Клон",
            "Британец",
            "Серый",
            "Кот",
            "Игривый",
            coefficientsDto,
            new PositionDto(10f, 10f),
            createdAt
        );

        await engine.HandleCatCreatedAsync(event1);
        await engine.HandleCatCreatedAsync(event2);

        Assert.Equal(1, engine.TrackedCatsCount);
    }

    [Fact]
    public async Task HandleCatCreatedAsync_WithRestoredVitals_RestoresStatsWithoutReset()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var @event = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Снежок",
            "Сиамский",
            "Белый",
            "Кот",
            "Спокойный",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 75,
            Hunger: 40,
            Happiness: 60,
            DeathTime: now.AddMinutes(30)
        );

        await engine.HandleCatCreatedAsync(@event);

        Assert.Equal(1, engine.TrackedCatsCount);
        Assert.True(engine.TryGetCat(catId, out var vitals));
        Assert.NotNull(vitals);
        Assert.Equal(75.0, vitals.Health);
        Assert.Equal(40.0, vitals.Hunger);
        Assert.Equal(60.0, vitals.Happiness);
    }

    [Fact]
    public async Task HandleCatCreatedAsync_WithAlreadyDeadCat_DoesNotTrackCat()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var catId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var @event = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            Guid.NewGuid(),
            "Призрак",
            "Дворовый",
            "Чёрный",
            "Кот",
            "Спокойный",
            new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            new PositionDto(10f, 10f),
            now,
            Health: 0,
            Hunger: 100,
            Happiness: 0,
            DeathTime: now.AddMinutes(-5)
        );

        await engine.HandleCatCreatedAsync(@event);

        Assert.Equal(0, engine.TrackedCatsCount);
        Assert.False(engine.TryGetCat(catId, out _));
    }
}
