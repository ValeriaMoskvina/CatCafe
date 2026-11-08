using CatCafe.Server.Application;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Cats.Validators;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using FluentAssertions;
using FluentValidation;
using FluentValidation.TestHelper;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.UnitTests.Validation;

public class CatValidatorsTests
{
    private readonly CreateCatRequestValidator _createCatValidator = new();
    private readonly UpdateCatMovementRequestValidator _movementValidator = new();

    #region CreateCatRequestValidator Tests

    [Fact]
    public void CreateCatValidator_ShouldPass_WhenRequestIsValid()
    {
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateCatValidator_ShouldFail_WhenNameIsEmptyOrWhitespace(string? name)
    {
        var request = new CreateCatRequest(
            name!,
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateCatValidator_ShouldPass_WhenNameIsBoundaryLength()
    {
        var name = new string('c', 64);
        var request = new CreateCatRequest(
            name,
            Gender.Female,
            CatBreed.MaineCoon,
            CoatColor.Black,
            CharacterType.Normal);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateCatValidator_ShouldFail_WhenNameExceeds64Characters()
    {
        var longName = new string('c', 65);
        var request = new CreateCatRequest(
            longName,
            Gender.Female,
            CatBreed.MaineCoon,
            CoatColor.Black,
            CharacterType.Normal);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateCatValidator_ShouldFail_WhenGenderIsInvalidEnum()
    {
        var request = new CreateCatRequest(
            "Whiskers",
            (Gender)999,
            CatBreed.BritishShorthair,
            CoatColor.White,
            CharacterType.Friendly);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Gender);
    }

    [Fact]
    public void CreateCatValidator_ShouldFail_WhenBreedIsInvalidEnum()
    {
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            (CatBreed)999,
            CoatColor.White,
            CharacterType.Friendly);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Breed);
    }

    [Fact]
    public void CreateCatValidator_ShouldFail_WhenCoatColorIsInvalidEnum()
    {
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            CatBreed.BritishShorthair,
            (CoatColor)999,
            CharacterType.Friendly);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.CoatColor);
    }

    [Fact]
    public void CreateCatValidator_ShouldFail_WhenCharacterIsInvalidEnum()
    {
        var request = new CreateCatRequest(
            "Whiskers",
            Gender.Male,
            CatBreed.BritishShorthair,
            CoatColor.White,
            (CharacterType)999);

        var result = _createCatValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Character);
    }

    #endregion

    #region UpdateCatMovementRequestValidator Tests

    [Fact]
    public void UpdateCatMovementValidator_ShouldPass_WhenRequestIsValid()
    {
        var request = new UpdateCatMovementRequest(
            1,
            CatActionType.Walk,
            new Position(0, 0),
            new Position(5, 5),
            2.5f,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void UpdateCatMovementValidator_ShouldFail_WhenMovementVersionIsZeroOrNegative(long version)
    {
        var request = new UpdateCatMovementRequest(
            version,
            CatActionType.Walk,
            new Position(0, 0),
            new Position(5, 5),
            2.5f,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.MovementVersion);
    }

    [Fact]
    public void UpdateCatMovementValidator_ShouldPass_WhenMovementVersionIsGreaterThanZero()
    {
        var request = new UpdateCatMovementRequest(
            1,
            CatActionType.Stand,
            new Position(0, 0),
            new Position(0, 0),
            0f,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.MovementVersion);
    }

    [Fact]
    public void UpdateCatMovementValidator_ShouldFail_WhenActionIsInvalidEnum()
    {
        var request = new UpdateCatMovementRequest(
            1,
            (CatActionType)999,
            new Position(0, 0),
            new Position(5, 5),
            2.5f,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Action);
    }

    [Theory]
    [InlineData(-0.01f)]
    [InlineData(-1.0f)]
    public void UpdateCatMovementValidator_ShouldFail_WhenSpeedIsNegative(float negativeSpeed)
    {
        var request = new UpdateCatMovementRequest(
            1,
            CatActionType.Walk,
            new Position(0, 0),
            new Position(5, 5),
            negativeSpeed,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Speed);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(10.0f)]
    public void UpdateCatMovementValidator_ShouldPass_WhenSpeedIsZeroOrPositive(float validSpeed)
    {
        var request = new UpdateCatMovementRequest(
            1,
            CatActionType.Walk,
            new Position(0, 0),
            new Position(5, 5),
            validSpeed,
            DateTimeOffset.UtcNow);

        var result = _movementValidator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.Speed);
    }

    #endregion

    #region Dependency Injection Registration Test

    [Fact]
    public void AddApplication_ShouldRegisterCatValidators()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        var provider = services.BuildServiceProvider();

        provider.GetService<IValidator<CreateCatRequest>>().Should().NotBeNull()
            .And.BeOfType<CreateCatRequestValidator>();
        provider.GetService<IValidator<UpdateCatMovementRequest>>().Should().NotBeNull()
            .And.BeOfType<UpdateCatMovementRequestValidator>();
    }

    #endregion
}
