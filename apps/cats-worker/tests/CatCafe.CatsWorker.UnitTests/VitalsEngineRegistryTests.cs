using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.CatsWorker.UnitTests.Mocks;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.CatsWorker.UnitTests;

public class VitalsEngineRegistryTests
{
    [Fact]
    public void TryAddCat_NewCat_ReturnsTrueAndIncreasesCount()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        var added = engine.TryAddCat(cat);

        Assert.True(added);
        Assert.Equal(1, engine.TrackedCatsCount);
        Assert.True(engine.TryGetCat(cat.Id, out var retrieved));
        Assert.Same(cat, retrieved);
    }

    [Fact]
    public void TryAddCat_DuplicateCat_ReturnsFalseAndDoesNotDuplicate()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        engine.TryAddCat(cat);
        var addedAgain = engine.TryAddCat(cat);

        Assert.False(addedAgain);
        Assert.Equal(1, engine.TrackedCatsCount);
    }

    [Fact]
    public void TryGetCat_NonExistingCat_ReturnsFalse()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);

        var found = engine.TryGetCat(Guid.NewGuid(), out var vitals);

        Assert.False(found);
        Assert.Null(vitals);
    }

    [Fact]
    public void TryRemoveCat_ExistingCat_RemovesAndDecreasesCount()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var cat = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        engine.TryAddCat(cat);

        var removed = engine.TryRemoveCat(cat.Id, out var removedCat);

        Assert.True(removed);
        Assert.Same(cat, removedCat);
        Assert.Equal(0, engine.TrackedCatsCount);
        Assert.False(engine.TryGetCat(cat.Id, out _));
    }

    [Fact]
    public void TrackedCats_ReturnsSnapshotOfAllTrackedCats()
    {
        var engine = new VitalsEngine(new DummyCatVitalsPublisher(), NullLogger<VitalsEngine>.Instance);
        var cat1 = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);
        var cat2 = CatVitals.Create(Guid.NewGuid(), CatCoefficients.Default, DateTimeOffset.UtcNow);

        engine.TryAddCat(cat1);
        engine.TryAddCat(cat2);

        var snapshot = engine.TrackedCats;

        Assert.Equal(2, snapshot.Count);
        Assert.Contains(cat1, snapshot);
        Assert.Contains(cat2, snapshot);
    }
}
