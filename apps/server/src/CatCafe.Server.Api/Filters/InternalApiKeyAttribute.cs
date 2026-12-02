using System.Security.Cryptography;
using System.Text;
using CatCafe.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CatCafe.Server.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class InternalApiKeyAttribute : Attribute, IAsyncActionFilter
{
    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expectedKey = configuration[InternalApiDefaults.SyncKeyConfigurationKey];

        if (string.IsNullOrWhiteSpace(expectedKey))
        {
            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger<InternalApiKeyAttribute>()
                .LogWarning("Internal API key is not configured ({ConfigKey}); request to {Path} denied.",
                    InternalApiDefaults.SyncKeyConfigurationKey,
                    context.HttpContext.Request.Path);
            context.Result = Unauthorized();
            return Task.CompletedTask;
        }

        var providedKey = context.HttpContext.Request.Headers[InternalApiDefaults.HeaderName].FirstOrDefault();

        if (string.IsNullOrEmpty(providedKey) || !KeysEqual(expectedKey, providedKey))
        {
            context.Result = Unauthorized();
            return Task.CompletedTask;
        }

        return next();
    }

    private static bool KeysEqual(string expected, string provided)
    {
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
        return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
    }

    private static ObjectResult Unauthorized() => new(new ProblemDetails
    {
        Status = StatusCodes.Status401Unauthorized,
        Title = "Unauthorized",
        Detail = "Valid internal API key is required.",
        Type = "https://httpstatuses.com/401"
    })
    {
        StatusCode = StatusCodes.Status401Unauthorized
    };
}
