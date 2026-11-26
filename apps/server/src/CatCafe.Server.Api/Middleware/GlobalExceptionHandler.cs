using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatCafe.Server.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler>? logger = null)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger ?? NullLogger<GlobalExceptionHandler>.Instance;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails
        {
            Instance = httpContext.Request.Path
        };

        var traceId = Activity.Current?.TraceId.ToHexString() ?? httpContext.TraceIdentifier;
        var correlationId = httpContext.Items["CorrelationId"]?.ToString()
            ?? httpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault()
            ?? Activity.Current?.GetBaggageItem("correlation_id");

        switch (exception)
        {
            case ValidationException ve:
                problemDetails.Status = StatusCodes.Status400BadRequest;
                problemDetails.Title = "Validation Error";
                problemDetails.Detail = "One or more validation errors occurred.";
                problemDetails.Type = "https://httpstatuses.com/400";
                problemDetails.Extensions["errors"] = ve.Errors?
                    .GroupBy(e => e.PropertyName ?? string.Empty)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray()
                    ) ?? new Dictionary<string, string[]>();

                _logger.LogWarning(
                    "Validation error on {Method} {Path}. EventName: {EventName}, TraceId: {TraceId}, Errors: {ErrorCount}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    "ValidationErrorOccurred",
                    traceId,
                    ve.Errors?.Count() ?? 0);
                break;

            case UnauthorizedAccessException:
                problemDetails.Status = StatusCodes.Status401Unauthorized;
                problemDetails.Title = "Unauthorized";
                problemDetails.Detail = string.IsNullOrWhiteSpace(exception.Message) ? "Unauthorized" : exception.Message;
                problemDetails.Type = "https://httpstatuses.com/401";

                _logger.LogWarning(
                    "Unauthorized access on {Method} {Path}. EventName: {EventName}, TraceId: {TraceId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    "UnauthorizedAccessOccurred",
                    traceId);
                break;

            case ArgumentException or InvalidOperationException:
                problemDetails.Status = StatusCodes.Status400BadRequest;
                problemDetails.Title = "Bad Request";
                problemDetails.Detail = string.IsNullOrWhiteSpace(exception.Message) ? "Bad Request" : exception.Message;
                problemDetails.Type = "https://httpstatuses.com/400";

                _logger.LogWarning(
                    "Bad request on {Method} {Path}: {Message}. EventName: {EventName}, TraceId: {TraceId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    exception.Message,
                    "BadRequestOccurred",
                    traceId);
                break;

            case DbUpdateConcurrencyException:
                problemDetails.Status = StatusCodes.Status409Conflict;
                problemDetails.Title = "Concurrency Conflict";
                problemDetails.Detail = "Обнаружен конфликт параллельного обновления данных. Пожалуйста, повторите запрос.";
                problemDetails.Type = "https://httpstatuses.com/409";
                problemDetails.Extensions["traceId"] = traceId;
                if (!string.IsNullOrEmpty(correlationId))
                {
                    problemDetails.Extensions["correlationId"] = correlationId;
                }

                _logger.LogWarning(
                    exception,
                    "Concurrency conflict on {Method} {Path}. EventName: {EventName}, TraceId: {TraceId}, CorrelationId: {CorrelationId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    "ConcurrencyConflictOccurred",
                    traceId,
                    correlationId);
                break;

            default:
                problemDetails.Status = StatusCodes.Status500InternalServerError;
                problemDetails.Title = "Internal Server Error";
                problemDetails.Detail = "Произошла непредвиденная ошибка на сервере.";
                problemDetails.Type = "https://httpstatuses.com/500";
                problemDetails.Extensions["traceId"] = traceId;
                if (!string.IsNullOrEmpty(correlationId))
                {
                    problemDetails.Extensions["correlationId"] = correlationId;
                }

                _logger.LogError(
                    exception,
                    "Unhandled exception occurred while processing request {Method} {Path}. EventName: {EventName}, TraceId: {TraceId}, CorrelationId: {CorrelationId}",
                    httpContext.Request.Method,
                    httpContext.Request.Path,
                    "UnhandledExceptionOccurred",
                    traceId,
                    correlationId);
                break;
        }

        httpContext.Response.StatusCode = problemDetails.Status.Value;

        var written = await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });

        if (!written && !httpContext.Response.HasStarted)
        {
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        }

        return true;
    }
}
