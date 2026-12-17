using System.Diagnostics;
using CatCafe.Contracts.Observability;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CatCafe.Server.Api.Middleware;

public class HttpMetricsMiddleware
{
    private readonly RequestDelegate _next;

    public HttpMetricsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (path.Equals("/metrics", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var initialRoute = GetNormalizedRoute(context);

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var method = context.Request.Method;
            var statusCode = context.Response.StatusCode.ToString();
            var finalRoute = GetNormalizedRoute(context);
            var route = finalRoute != "unmatched" ? finalRoute : initialRoute;
            var statusFamily = GetStatusFamily(context, context.Response.StatusCode);

            CatCafeMetrics.HttpRequestDurationSeconds
                .WithLabels(method, route, statusCode)
                .Observe(stopwatch.Elapsed.TotalSeconds);

            CatCafeMetrics.HttpRequestsTotal
                .WithLabels(method, route, statusCode, statusFamily)
                .Inc();
        }
    }

    public static string GetNormalizedRoute(HttpContext context)
    {
        var endpoint = context.GetEndpoint() as RouteEndpoint
            ?? context.Features.Get<IExceptionHandlerFeature>()?.Endpoint as RouteEndpoint;
        if (endpoint != null && !string.IsNullOrWhiteSpace(endpoint.RoutePattern.RawText))
        {
            var rawText = endpoint.RoutePattern.RawText.Trim();
            return rawText.StartsWith('/') ? rawText : "/" + rawText;
        }

        var path = context.Request.Path.Value ?? "/";
        if (path.StartsWith("/health", StringComparison.OrdinalIgnoreCase))
        {
            return "/health";
        }
        if (path.StartsWith("/hubs", StringComparison.OrdinalIgnoreCase))
        {
            return "/hubs/cafe";
        }

        return "unmatched";
    }

    public static string GetStatusFamily(HttpContext context, int statusCode)
    {
        if (context.RequestAborted.IsCancellationRequested)
        {
            return "canceled";
        }

        return statusCode switch
        {
            >= 200 and < 300 => "2xx",
            >= 300 and < 400 => "3xx",
            >= 400 and < 500 => "4xx",
            >= 500 and < 600 => "5xx",
            _ => "unknown"
        };
    }
}
