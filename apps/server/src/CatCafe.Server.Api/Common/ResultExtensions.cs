using System.Diagnostics;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Domain.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Common;

public static class ResultExtensions
{
    public static IActionResult ToProblemDetails(this Result result, HttpContext? httpContext = null)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Невозможно преобразовать успешный Result в объект ошибки.");
        }

        var statusCode = result.Error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = result.Error.Code,
            Detail = result.Error.Description,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext?.Request.Path
        };

        var traceId = Activity.Current?.TraceId.ToHexString() ?? httpContext?.TraceIdentifier;
        if (!string.IsNullOrEmpty(traceId))
        {
            problemDetails.Extensions["traceId"] = traceId;
        }

        var correlationId = httpContext?.Items["CorrelationId"]?.ToString()
            ?? httpContext?.Request.Headers["X-Correlation-ID"].FirstOrDefault()
            ?? CorrelationContext.Current
            ?? Activity.Current?.GetBaggageItem("correlation_id");

        if (!string.IsNullOrEmpty(correlationId))
        {
            problemDetails.Extensions["correlationId"] = correlationId;
        }

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }

    public static IActionResult ToProblemDetails<T>(this Result<T> result, HttpContext? httpContext = null)
    {
        return ((Result)result).ToProblemDetails(httpContext);
    }
}

