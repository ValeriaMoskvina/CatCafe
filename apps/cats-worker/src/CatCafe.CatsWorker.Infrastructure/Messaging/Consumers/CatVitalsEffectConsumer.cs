using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatVitalsEffectConsumer(IVitalsEngine vitalsEngine) : IConsumer<CatVitalsEffectIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatVitalsEffectIntegrationEvent> context)
    {
        await vitalsEngine.HandleVitalsEffectAsync(context.Message, context.CancellationToken);
    }
}
