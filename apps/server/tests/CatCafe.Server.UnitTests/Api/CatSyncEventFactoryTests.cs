using CatCafe.Server.Api.Common;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using FluentAssertions;

namespace CatCafe.Server.UnitTests.Api;

public class CatSyncEventFactoryTests
{
    private static Cat CreateCat(CatStateSnapshot state) => new(
        id: Guid.NewGuid(),
        ownerId: Guid.NewGuid(),
        name: "Murzik",
        gender: Gender.Male,
        color: CoatColor.Orange,
        breed: CatBreed.BritishShorthair,
        character: CatCharacter.Friendly,
        coefficients: new CatCoefficients(1.5f, 1.2f, 0.9f),
        birthday: DateTimeOffset.UtcNow.AddDays(-5),
        initialState: state,
        initialPosition: new Position(3f, 4f));

    [Fact]
    public void Create_CopiesCurrentVitalsAndDeathTime_InsteadOfDefaults()
    {
        var deathTime = DateTimeOffset.UtcNow.AddMinutes(20);
        var cat = CreateCat(new CatStateSnapshot(health: 42, hunger: 77, happiness: 13, deathTime: deathTime));

        var evt = CatSyncEventFactory.Create(cat);

        evt.CatId.Should().Be(cat.Id);
        evt.OwnerId.Should().Be(cat.OwnerId);
        evt.Health.Should().Be(42);
        evt.Hunger.Should().Be(77);
        evt.Happiness.Should().Be(13);
        evt.DeathTime.Should().Be(deathTime);
        evt.Coefficients.Tactility.Should().Be(1.5f);
        evt.InitialPosition.X.Should().Be(3f);
        evt.InitialPosition.Y.Should().Be(4f);
    }

    [Fact]
    public void Create_WhenDeathTimeNotSet_LeavesDeathTimeNull()
    {
        var cat = CreateCat(new CatStateSnapshot(100, 0, 100));

        var evt = CatSyncEventFactory.Create(cat);

        evt.DeathTime.Should().BeNull();
    }

    [Fact]
    public void Create_UsesCurrentTimeAsOccurredOn_NotBirthday()
    {
        var before = DateTimeOffset.UtcNow;
        var cat = CreateCat(new CatStateSnapshot(50, 50, 50));

        var evt = CatSyncEventFactory.Create(cat);

        evt.OccurredOn.Should().BeOnOrAfter(before);
        evt.EventId.Should().NotBe(Guid.Empty);
    }
}
