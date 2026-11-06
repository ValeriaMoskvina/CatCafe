using CatCafe.Server.Domain.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Common;

public static class ResultExtensions
{
    public static IActionResult ToProblemDetails(this Result result)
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

        return new ObjectResult(new ProblemDetails
        {
            Status = statusCode,
            Title = result.Error.Code,
            Detail = result.Error.Description,
            Type = $"https://httpstatuses.com/{statusCode}"
        })
        {
            StatusCode = statusCode
        };
    }

    public static IActionResult ToProblemDetails<T>(this Result<T> result)
    {
        return ((Result)result).ToProblemDetails();
    }
}

