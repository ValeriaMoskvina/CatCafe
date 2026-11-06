using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;

namespace CatCafe.Server.UnitTests.Domain;

public class CatTests
{
    private static Cat CreateTestCat(CharacterType characterType = CharacterType.Normal)
    {
        var character = CatCharacter.FromType(characterType);
        var coefficients = CatCoefficients.Default();

        return new Cat(
            id: Guid.NewGuid(),
            ownerId: Guid.NewGuid(),
            name: "Barsik",
            gender: Gender.Male,
            color: CoatColor.Orange,
            breed: CatBreed.BritishShorthair,
            character: character,
            coefficients: coefficients,
            birthday: DateTimeOffset.UtcNow.AddYears(-1),
            initialState: CatStateSnapshot.Initial(),
            initialPosition: new Position(10f, 10f));
    }

    [Fact]
    public void Feed_WhenHungry_DecreasesHungerAndRestoresHealth()
    {
        // Arrange
        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 80, hunger: 50, happiness: 50));

        // Act
        var result = cat.Feed(cat.OwnerId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(cat.State.Hunger < 50);
        Assert.True(cat.State.Health >= 80);
    }

    [Fact]
    public void Feed_WhenFull_ReturnsFailure()
    {
        // Arrange
        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 100, hunger: 0, happiness: 50));

        // Act
        var result = cat.Feed(cat.OwnerId);

        // Assert
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Pet_WhenNotAtMaxHappiness_IncreasesHappiness()
    {
        // Arrange
        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 100, hunger: 20, happiness: 50));

        // Act
        var result = cat.Pet(cat.OwnerId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(cat.State.Happiness > 50);
    }

    [Fact]
    public void UpdateMovement_IncreasesMovementVersionAndSetsNewTarget()
    {
        // Arrange
        var cat = CreateTestCat();
        var newTarget = new Position(50f, 50f);
        var newMovement = new CatMovement(
            MovementVersion: 2,
            Action: CatActionType.Walk,
            StartPosition: new Position(10f, 10f),
            TargetPosition: newTarget,
            Speed: 2.5f,
            StartedAt: DateTimeOffset.UtcNow);

        // Act
        cat.UpdateMovement(newMovement);

        // Assert
        Assert.Equal(2, cat.Movement.MovementVersion);
        Assert.Equal(CatActionType.Walk, cat.Movement.Action);
        Assert.Equal(newTarget, cat.Movement.TargetPosition);
    }
}
