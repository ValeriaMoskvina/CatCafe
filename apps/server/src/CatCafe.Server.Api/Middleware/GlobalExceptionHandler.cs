using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Middleware;

/// <summary>
/// Глобальный обработчик исключений .NET 8 (RFC 7807 ProblemDetails).
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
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
                break;

            case UnauthorizedAccessException:
                problemDetails.Status = StatusCodes.Status401Unauthorized;
                problemDetails.Title = "Unauthorized";
                problemDetails.Detail = string.IsNullOrWhiteSpace(exception.Message) ? "Unauthorized" : exception.Message;
                problemDetails.Type = "https://httpstatuses.com/401";
                break;

            case ArgumentException or InvalidOperationException:
                problemDetails.Status = StatusCodes.Status400BadRequest;
                problemDetails.Title = "Bad Request";
                problemDetails.Detail = string.IsNullOrWhiteSpace(exception.Message) ? "Bad Request" : exception.Message;
                problemDetails.Type = "https://httpstatuses.com/400";
                break;

            default:
                problemDetails.Status = StatusCodes.Status500InternalServerError;
                problemDetails.Title = "Internal Server Error";
                problemDetails.Detail = "Произошла непредвиденная ошибка на сервере.";
                problemDetails.Type = "https://httpstatuses.com/500";
                problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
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
