using CatCafe.Server.Api.Middleware;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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

        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status400BadRequest);
        capturedContext.ProblemDetails.Title.Should().Be("Validation Error");
        capturedContext.ProblemDetails.Extensions.Should().ContainKey("errors");
        capturedContext.ProblemDetails.Extensions.Should().ContainKey("traceId");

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

        var httpContext = new DefaultHttpContext();
        var exception = new UnauthorizedAccessException("Custom unauthorized message");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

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

        var httpContext = new DefaultHttpContext();
        var exception = new ArgumentException("Parameter is invalid");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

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

        var httpContext = new DefaultHttpContext();
        var exception = new InvalidOperationException("Invalid operation in current state");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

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

        var result = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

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

    [Fact]
    public async Task TryHandleAsync_WhenGenericException_LogsErrorWithTraceIdAndCorrelationId()
    {
        var loggerMock = new Mock<Microsoft.Extensions.Logging.ILogger<GlobalExceptionHandler>>();
        var handler = new GlobalExceptionHandler(_problemDetailsServiceMock.Object, loggerMock.Object);

        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "test-trace-999"
        };
        httpContext.Items["CorrelationId"] = "test-corr-888";
        var exception = new InvalidProgramException("Critical failure");

        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Returns(new ValueTask<bool>(true));

        await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        loggerMock.Verify(
            x => x.Log(
                Microsoft.Extensions.Logging.LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Unhandled exception") && v.ToString()!.Contains("UnhandledExceptionOccurred")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task TryHandleAsync_WhenDbUpdateConcurrencyException_Returns409ConflictProblemDetails()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandler>>();
        var handler = new GlobalExceptionHandler(_problemDetailsServiceMock.Object, loggerMock.Object);

        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "trace-concurrency-409"
        };
        httpContext.Request.Method = "POST";
        httpContext.Request.Path = "/api/v1/cats";
        httpContext.Items["CorrelationId"] = "corr-concurrency-409";

        var exception = new DbUpdateConcurrencyException("Database operation expected to affect 1 row(s), but actually affected 0 row(s).");

        ProblemDetailsContext? capturedContext = null;
        _problemDetailsServiceMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(ctx => capturedContext = ctx)
            .Returns(new ValueTask<bool>(true));

        var result = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        result.Should().BeTrue();
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);

        capturedContext.Should().NotBeNull();
        capturedContext!.ProblemDetails.Status.Should().Be(StatusCodes.Status409Conflict);
        capturedContext.ProblemDetails.Title.Should().Be("Concurrency Conflict");
        capturedContext.ProblemDetails.Type.Should().Be("https://httpstatuses.com/409");
        capturedContext.ProblemDetails.Instance.Should().Be("/api/v1/cats");
        capturedContext.ProblemDetails.Extensions["traceId"].Should().Be("trace-concurrency-409");
        capturedContext.ProblemDetails.Extensions["correlationId"].Should().Be("corr-concurrency-409");

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("ConcurrencyConflictOccurred")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
