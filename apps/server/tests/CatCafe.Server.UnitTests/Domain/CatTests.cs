using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Errors;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;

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
    public void Feed_WhenWithinCooldown_ReturnsInteractionCooldown()
    {
        // Arrange
        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 80, hunger: 80, happiness: 50));
        var baseTime = DateTimeOffset.UtcNow;

        // Act 1: First feed
        var firstResult = cat.Feed(cat.OwnerId, baseTime);
        Assert.True(firstResult.IsSuccess);

        // Act 2: Immediate second feed (within 3 seconds)
        var secondResult = cat.Feed(cat.OwnerId, baseTime.AddSeconds(1));

        // Assert
        Assert.True(secondResult.IsFailure);
        Assert.Equal(CatErrors.InteractionCooldown.Code, secondResult.Error.Code);
        Assert.Equal(ErrorType.TooManyRequests, secondResult.Error.Type);

        // Act 3: Feed after cooldown expired (> 3 seconds)
        var thirdResult = cat.Feed(cat.OwnerId, baseTime.AddSeconds(4));
        Assert.True(thirdResult.IsSuccess);
    }

    [Fact]
    public void Pet_WhenWithinCooldown_ReturnsInteractionCooldown()
    {
        // Arrange
        var cat = CreateTestCat();
        cat.UpdateState(new CatStateSnapshot(health: 100, hunger: 20, happiness: 50));
        var baseTime = DateTimeOffset.UtcNow;

        // Act 1: First pet
        var firstResult = cat.Pet(cat.OwnerId, baseTime);
        Assert.True(firstResult.IsSuccess);

        // Act 2: Immediate second pet
        var secondResult = cat.Pet(cat.OwnerId, baseTime.AddSeconds(1));

        // Assert
        Assert.True(secondResult.IsFailure);
        Assert.Equal(ErrorType.TooManyRequests, secondResult.Error.Type);
    }

    [Fact]
    public void Interaction_WhenNotOwner_ReturnsForbidden()
    {
        // Arrange
        var cat = CreateTestCat();
        var strangerId = Guid.NewGuid();

        // Act
        var result = cat.Feed(strangerId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal(CatErrors.NotOwner.Code, result.Error.Code);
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
