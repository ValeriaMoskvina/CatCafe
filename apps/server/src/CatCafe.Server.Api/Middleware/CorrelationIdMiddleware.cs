using System.Diagnostics;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace CatCafe.Server.Api.Middleware;

public class CorrelationIdMiddleware
{
    public const string CorrelationIdHeaderName = "X-Correlation-ID";
    public const string CorrelationIdItemKey = "CorrelationId";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId;
        if (context.Request.Headers.TryGetValue(CorrelationIdHeaderName, out StringValues headerValues)
            && !StringValues.IsNullOrEmpty(headerValues)
            && !string.IsNullOrWhiteSpace(headerValues[0]))
        {
            correlationId = headerValues[0]!;
        }
        else
        {
            correlationId = Guid.NewGuid().ToString();
        }

        context.Items[CorrelationIdItemKey] = correlationId;

        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(CorrelationIdHeaderName))
            {
                context.Response.Headers[CorrelationIdHeaderName] = correlationId;
            }
            return Task.CompletedTask;
        });

        var activity = Activity.Current;
        if (activity != null)
        {
            activity.SetBaggage("correlation_id", correlationId);
            activity.SetTag("correlation_id", correlationId);
        }

        var previousCorrelationId = CorrelationContext.Current;
        CorrelationContext.Current = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("correlation_id", correlationId))
        {
            try
            {
                await _next(context);
            }
            finally
            {
                CorrelationContext.Current = previousCorrelationId;
            }
        }
    }
}
