using System.Diagnostics;
using CatCafe.Contracts.Observability;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

public sealed class CorrelationIdConsumeFilter<T>(
    ILogger<CorrelationIdConsumeFilter<T>> logger) : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var correlationId = ResolveCorrelationId(context);
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            await next.Send(context);
            return;
        }

        var activity = Activity.Current;
        if (activity != null)
        {
            if (string.IsNullOrWhiteSpace(activity.GetBaggageItem(CorrelationContext.BaggageKey)))
            {
                activity.SetBaggage(CorrelationContext.BaggageKey, correlationId);
            }

            activity.SetTag(CorrelationContext.BaggageKey, correlationId);
        }

        using var ambientScope = CorrelationContext.Push(correlationId);
        using var logScope = logger.BeginScope(new Dictionary<string, object>
        {
            [CorrelationContext.LogPropertyName] = correlationId
        });

        await next.Send(context);
    }

    public void Probe(ProbeContext context)
    {
        context.CreateFilterScope("correlationIdConsume");
    }

    private static string? ResolveCorrelationId(ConsumeContext<T> context)
    {
        var headerValue = context.Headers.Get<string>(CorrelationContext.HeaderName)
            ?? context.Headers.Get<string>("X-Correlation-ID");

        if (!string.IsNullOrWhiteSpace(headerValue))
        {
            return headerValue;
        }

        var activityBaggage = Activity.Current?.GetBaggageItem(CorrelationContext.BaggageKey);
        if (!string.IsNullOrWhiteSpace(activityBaggage))
        {
            return activityBaggage;
        }

        return context.CorrelationId?.ToString();
    }
}

public sealed class CorrelationIdPublishFilter<T> : IFilter<PublishContext<T>>
    where T : class
{
    public Task Send(PublishContext<T> context, IPipe<PublishContext<T>> next)
    {
        var existing = context.Headers.Get<string>(CorrelationContext.HeaderName)
            ?? context.Headers.Get<string>("X-Correlation-ID");

        if (string.IsNullOrWhiteSpace(existing))
        {
            var correlationId = CorrelationContext.Current
                ?? Activity.Current?.GetBaggageItem(CorrelationContext.BaggageKey);

            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                context.Headers.Set(CorrelationContext.HeaderName, correlationId);
            }
        }

        return next.Send(context);
    }

    public void Probe(ProbeContext context)
    {
        context.CreateFilterScope("correlationIdPublish");
    }
}
