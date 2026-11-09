using CatCafe.Server.Api.Middleware;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CatCafe.Server.UnitTests.Api;

public class GlobalExceptionHandlerTests
{
    private readonly Mock<IProblemDetailsService> _problemDetailsServiceMock;
    private readonly GlobalExceptionHandler _handler;

    public GlobalExceptionHandlerTests()
    {
        _problemDetailsServiceMock = new Mock<IProblemDetailsService>();
        _handler = new GlobalExceptionHandler(_problemDetailsServiceMock.Object);
    }

    [Fact]
    public async Task TryHandleAsync_WhenValidationException_ReturnsBadRequestWithValidationErrors()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var failures = new List<ValidationFailure>
        {
            new("Email", "Email is required"),
            new("Email", "Invalid email format"),
            new("Age", "Age must be greater than 0")
        };
        var exception = new ValidationException(failures);

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        // Act
        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status400BadRequest);
        capturedContext.ProblemDetails.Title.Should().Be("Validation Error");
        capturedContext.ProblemDetails.Extensions.Should().ContainKey("errors");

        var errors = capturedContext.ProblemDetails.Extensions["errors"] as IDictionary<string, string[]>;
        errors.Should().NotBeNull();
        errors!.Should().ContainKey("Email");
        errors!["Email"].Should().BeEquivalentTo(new[] { "Email is required", "Invalid email format" });
        errors.Should().ContainKey("Age");
        errors!["Age"].Should().BeEquivalentTo(new[] { "Age must be greater than 0" });
    }

    [Fact]
    public async Task TryHandleAsync_WhenUnauthorizedAccessException_ReturnsUnauthorized()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var exception = new UnauthorizedAccessException("Custom unauthorized message");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        // Act
        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status401Unauthorized);
        capturedContext.ProblemDetails.Title.Should().Be("Unauthorized");
        capturedContext.ProblemDetails.Detail.Should().Be("Custom unauthorized message");
    }

    [Fact]
    public async Task TryHandleAsync_WhenArgumentException_ReturnsBadRequest()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var exception = new ArgumentException("Parameter is invalid");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        // Act
        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status400BadRequest);
        capturedContext.ProblemDetails.Title.Should().Be("Bad Request");
        capturedContext.ProblemDetails.Detail.Should().Be("Parameter is invalid");
    }

    [Fact]
    public async Task TryHandleAsync_WhenInvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var exception = new InvalidOperationException("Invalid operation in current state");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        // Act
        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status400BadRequest);
        capturedContext.ProblemDetails.Title.Should().Be("Bad Request");
        capturedContext.ProblemDetails.Detail.Should().Be("Invalid operation in current state");
    }

    [Fact]
    public async Task TryHandleAsync_WhenGenericException_ReturnsInternalServerErrorAndMasksDetails()
    {
        // Arrange
        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "test-trace-id-12345"
        };
        var exception = new Exception("Critical sensitive internal failure info");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        // Act
        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status500InternalServerError);
        capturedContext.ProblemDetails.Title.Should().Be("Internal Server Error");
        capturedContext.ProblemDetails.Detail.Should().Be("Произошла непредвиденная ошибка на сервере.");
        capturedContext.ProblemDetails.Detail.Should().NotContain("Critical sensitive internal failure info");
        capturedContext.ProblemDetails.Extensions.Should().ContainKey("traceId");
        capturedContext.ProblemDetails.Extensions["traceId"].Should().Be("test-trace-id-12345");
    }
}
