using CatCafe.Server.Application;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Application.Users.Validators;
using FluentAssertions;
using FluentValidation;
using FluentValidation.TestHelper;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.UnitTests.Validation;

public class UserValidatorsTests
{
    private readonly RegisterUserRequestValidator _registerValidator = new();
    private readonly LoginUserRequestValidator _loginValidator = new();
    private readonly RefreshTokenRequestValidator _refreshTokenValidator = new();
    private readonly RevokeTokenRequestValidator _revokeTokenValidator = new();

    #region RegisterUserRequestValidator Tests

    [Fact]
    public void RegisterValidator_ShouldPass_WhenRequestIsValid()
    {
        var request = new RegisterUserRequest("validuser", "user@example.com", "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RegisterValidator_ShouldFail_WhenUsernameIsEmptyOrWhitespace(string? username)
    {
        var request = new RegisterUserRequest(username!, "user@example.com", "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("ab")]
    public void RegisterValidator_ShouldFail_WhenUsernameIsTooShort(string username)
    {
        var request = new RegisterUserRequest(username, "user@example.com", "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Fact]
    public void RegisterValidator_ShouldFail_WhenUsernameIsTooLong()
    {
        var longUsername = new string('a', 65);
        var request = new RegisterUserRequest(longUsername, "user@example.com", "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Username);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(64)]
    public void RegisterValidator_ShouldPass_WhenUsernameIsBoundaryLength(int length)
    {
        var username = new string('a', length);
        var request = new RegisterUserRequest(username, "user@example.com", "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.Username);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RegisterValidator_ShouldFail_WhenEmailIsEmptyOrWhitespace(string? email)
    {
        var request = new RegisterUserRequest("validuser", email!, "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("plainaddress")]
    [InlineData("@missinguser.com")]
    [InlineData("user@")]
    [InlineData("user@@example.com")]
    public void RegisterValidator_ShouldFail_WhenEmailFormatIsInvalid(string invalidEmail)
    {
        var request = new RegisterUserRequest("validuser", invalidEmail, "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void RegisterValidator_ShouldFail_WhenEmailExceeds256Characters()
    {
        var longLocalPart = new string('a', 250);
        var longEmail = $"{longLocalPart}@example.com";
        var request = new RegisterUserRequest("validuser", longEmail, "password123");

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RegisterValidator_ShouldFail_WhenPasswordIsEmptyOrWhitespace(string? password)
    {
        var request = new RegisterUserRequest("validuser", "user@example.com", password!);

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("12")]
    [InlineData("12345")]
    public void RegisterValidator_ShouldFail_WhenPasswordIsShorterThan6Characters(string shortPassword)
    {
        var request = new RegisterUserRequest("validuser", "user@example.com", shortPassword);

        var result = _registerValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void RegisterValidator_ShouldPass_WhenPasswordIsBoundaryLength()
    {
        var request = new RegisterUserRequest("validuser", "user@example.com", "123456");

        var result = _registerValidator.TestValidate(request);

        result.ShouldNotHaveValidationErrorFor(x => x.Password);
    }

    #endregion

    #region LoginUserRequestValidator Tests

    [Fact]
    public void LoginValidator_ShouldPass_WhenRequestIsValid()
    {
        var request = new LoginUserRequest("user@example.com", "password123");

        var result = _loginValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LoginValidator_ShouldFail_WhenEmailIsEmptyOrWhitespace(string? email)
    {
        var request = new LoginUserRequest(email!, "password123");

        var result = _loginValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("plainaddress")]
    [InlineData("@missinguser.com")]
    [InlineData("user@")]
    [InlineData("user@@example.com")]
    public void LoginValidator_ShouldFail_WhenEmailIsInvalidFormat(string email)
    {
        var request = new LoginUserRequest(email, "password123");

        var result = _loginValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LoginValidator_ShouldFail_WhenPasswordIsEmptyOrWhitespace(string? password)
    {
        var request = new LoginUserRequest("user@example.com", password!);

        var result = _loginValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    #endregion

    #region RefreshTokenRequestValidator Tests

    [Fact]
    public void RefreshTokenValidator_ShouldPass_WhenTokenIsValid()
    {
        var request = new RefreshTokenRequest("sample-valid-refresh-token");

        var result = _refreshTokenValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RefreshTokenValidator_ShouldFail_WhenTokenIsEmptyOrWhitespace(string? token)
    {
        var request = new RefreshTokenRequest(token!);

        var result = _refreshTokenValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
    }

    #endregion

    #region RevokeTokenRequestValidator Tests

    [Fact]
    public void RevokeTokenValidator_ShouldPass_WhenTokenIsValid()
    {
        var request = new RevokeTokenRequest("sample-valid-refresh-token");

        var result = _revokeTokenValidator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RevokeTokenValidator_ShouldFail_WhenTokenIsEmptyOrWhitespace(string? token)
    {
        var request = new RevokeTokenRequest(token!);

        var result = _revokeTokenValidator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.RefreshToken);
    }

    #endregion

    #region Dependency Injection Registration Test

    [Fact]
    public void AddApplication_ShouldRegisterUserValidators()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        var provider = services.BuildServiceProvider();

        provider.GetService<IValidator<RegisterUserRequest>>().Should().NotBeNull()
            .And.BeOfType<RegisterUserRequestValidator>();
        provider.GetService<IValidator<LoginUserRequest>>().Should().NotBeNull()
            .And.BeOfType<LoginUserRequestValidator>();
        provider.GetService<IValidator<RefreshTokenRequest>>().Should().NotBeNull()
            .And.BeOfType<RefreshTokenRequestValidator>();
        provider.GetService<IValidator<RevokeTokenRequest>>().Should().NotBeNull()
            .And.BeOfType<RevokeTokenRequestValidator>();
    }

    #endregion
}
