using System.Net;
using System.Net.Http.Json;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

public class AuthEndpointsTests : IClassFixture<CatCafeWebApplicationFactory>
{
    private readonly CatCafeWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidData_Returns201CreatedAndTokens()
    {

        var email = $"valid_{Guid.NewGuid():N}@example.com";
        var username = "validuser";
        var request = new RegisterUserRequest(username, email, "Password123!");

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
        authResponse.Should().NotBeNull();
        authResponse!.Token.Should().NotBeNullOrWhiteSpace();
        authResponse.RefreshToken.Should().NotBeNullOrWhiteSpace();
        authResponse.UserId.Should().NotBeEmpty();
        authResponse.Email.Should().Be(email);
        authResponse.Username.Should().Be(username);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409Conflict()
    {

        var email = $"duplicate_{Guid.NewGuid():N}@example.com";
        var request1 = new RegisterUserRequest("user1", email, "Password123!");
        var request2 = new RegisterUserRequest("user2", email, "Password123!");

        var response1 = await _client.PostAsJsonAsync("/api/v1/auth/register", request1);
        response1.StatusCode.Should().Be(HttpStatusCode.Created);

        var response2 = await _client.PostAsJsonAsync("/api/v1/auth/register", request2);

        response2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WithInvalidData_Returns400BadRequest()
    {

        var invalidRequests = new[]
        {
            new RegisterUserRequest("", $"invalid_{Guid.NewGuid():N}@example.com", "Password123!"),
            new RegisterUserRequest("validuser", "invalid-email-format", "Password123!"),
            new RegisterUserRequest("validuser", $"invalid_{Guid.NewGuid():N}@example.com", "123")
        };

        foreach (var request in invalidRequests)
        {

            var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns200OkAndTokens()
    {

        var email = $"login_valid_{Guid.NewGuid():N}@example.com";
        var password = "SecurePassword123!";
        var username = "loginuser";

        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest(username, email, password));
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var loginRequest = new LoginUserRequest(email, password);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginResult = await response.Content.ReadFromJsonAsync<AuthResponse>();
        loginResult.Should().NotBeNull();
        loginResult!.Token.Should().NotBeNullOrWhiteSpace();
        loginResult.RefreshToken.Should().NotBeNullOrWhiteSpace();
        loginResult.UserId.Should().Be(registerResult!.UserId);
        loginResult.Email.Should().Be(email);
        loginResult.Username.Should().Be(username);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401Unauthorized()
    {

        var email = $"login_wrong_{Guid.NewGuid():N}@example.com";
        var correctPassword = "CorrectPassword123!";
        var wrongPassword = "WrongPassword999!";

        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("wrongpassuser", email, correctPassword));
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var loginRequest = new LoginUserRequest(email, wrongPassword);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_Returns200OkAndRotatedTokens()
    {

        var email = $"refresh_valid_{Guid.NewGuid():N}@example.com";
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("refreshuser", email, "Password123!"));
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var initialRefreshToken = registerResult!.RefreshToken;
        var initialAccessToken = registerResult.Token;

        var refreshRequest = new RefreshTokenRequest(initialRefreshToken);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshResult = await response.Content.ReadFromJsonAsync<AuthResponse>();
        refreshResult.Should().NotBeNull();
        refreshResult!.Token.Should().NotBeNullOrWhiteSpace();
        refreshResult.RefreshToken.Should().NotBeNullOrWhiteSpace();
        refreshResult.RefreshToken.Should().NotBe(initialRefreshToken);
        refreshResult.UserId.Should().Be(registerResult.UserId);
        refreshResult.Email.Should().Be(registerResult.Email);
    }

    [Fact]
    public async Task RefreshToken_WithReusedToken_TriggersReuseDetection_Returns401Unauthorized()
    {

        var email = $"reuse_{Guid.NewGuid():N}@example.com";
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("reuseuser", email, "Password123!"));
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var token0 = registerResult!.RefreshToken;

        var refreshResponse1 = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(token0));
        refreshResponse1.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshResult1 = await refreshResponse1.Content.ReadFromJsonAsync<AuthResponse>();
        var token1 = refreshResult1!.RefreshToken;

        var reuseResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(token0));

        reuseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var familyRevokedResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(token1));

        familyRevokedResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RevokeToken_WithValidToken_Returns200Ok_AndSubsequentRefreshReturns401()
    {

        var email = $"revoke_{Guid.NewGuid():N}@example.com";
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("revokeuser", email, "Password123!"));
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();

        var refreshToken = registerResult!.RefreshToken;

        var revokeResponse = await _client.PostAsJsonAsync("/api/v1/auth/revoke", new RevokeTokenRequest(refreshToken));

        revokeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(refreshToken));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
