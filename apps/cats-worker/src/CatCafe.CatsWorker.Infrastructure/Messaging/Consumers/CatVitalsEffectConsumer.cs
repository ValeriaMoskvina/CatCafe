using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatVitalsEffectConsumer : IConsumer<CatVitalsEffectIntegrationEvent>
{
    private readonly IVitalsEngine _vitalsEngine;

    public CatVitalsEffectConsumer(IVitalsEngine vitalsEngine)
    {
        _vitalsEngine = vitalsEngine;
    }

    public async Task Consume(ConsumeContext<CatVitalsEffectIntegrationEvent> context)
    {
        await _vitalsEngine.HandleVitalsEffectAsync(context.Message, context.CancellationToken);
    }
}
