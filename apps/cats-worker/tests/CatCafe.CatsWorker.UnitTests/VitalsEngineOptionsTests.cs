using CatCafe.CatsWorker.Application.Configuration;
using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.CatsWorker.UnitTests.Mocks;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.CatsWorker.UnitTests;

public class VitalsEngineOptionsTests
{
    [Fact]
    public async Task TickAsync_WithCustomOptions_AppliesCustomDegradationRates()
    {
        var customOptions = new VitalsEngineOptions
        {
            HungerIncreasePerMinute = 6.0,
            HappinessDecreasePerMinute = 3.0,
            HealthDamagePerMinute = 12.0
        };

        var optionsWrapper = Microsoft.Extensions.Options.Options.Create(customOptions);
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance, optionsWrapper);

        var cat = CatVitals.Create(Guid.NewGuid(), new CatCoefficients(1.0, 1.0, 1.0), DateTimeOffset.UtcNow);
        engine.TryAddCat(cat);

        await engine.TickAsync(TimeSpan.FromSeconds(60), DateTimeOffset.UtcNow);

        Assert.Equal(6.0, cat.Hunger, precision: 2);
        Assert.Equal(97.0, cat.Happiness, precision: 2);
        Assert.Equal(100.0, cat.Health);
    }

    [Fact]
    public void CalculateDeathTime_WithCustomOptions_CalculatesProportionalDuration()
    {
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        var deathTimeDefault = cat.CalculateDeathTime(now, 2.0, 1.5, 5.0);
        var deathTimeFast = cat.CalculateDeathTime(now, 4.0, 3.0, 10.0);

        Assert.NotNull(deathTimeDefault);
        Assert.NotNull(deathTimeFast);
        Assert.True(deathTimeFast < deathTimeDefault);
    }
}
