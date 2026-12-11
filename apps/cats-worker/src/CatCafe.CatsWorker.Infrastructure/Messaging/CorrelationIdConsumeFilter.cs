using System.Diagnostics;
using CatCafe.Contracts.Observability;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

public sealed class CorrelationIdConsumeFilter<T> : IFilter<ConsumeContext<T>> where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var correlationId = context.Headers.Get<string>("x-correlation-id")
            ?? Activity.Current?.GetBaggageItem("correlation_id")
            ?? context.CorrelationId?.ToString();

        var previous = CorrelationContext.Current;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            CorrelationContext.Current = correlationId;
            Activity.Current?.SetBaggage("correlation_id", correlationId);
            Activity.Current?.SetTag("correlation_id", correlationId);
        }

        try
        {
            await next.Send(context);
        }
        finally
        {
            CorrelationContext.Current = previous;
        }
    }

    public void Probe(ProbeContext context)
    {
        context.CreateFilterScope("correlationId");
    }
}
