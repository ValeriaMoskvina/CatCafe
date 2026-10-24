using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatActionChangedConsumer : IConsumer<CatActionChangedIntegrationEvent>
{
    private readonly IVitalsEngine _vitalsEngine;

    public CatActionChangedConsumer(IVitalsEngine vitalsEngine)
    {
        _vitalsEngine = vitalsEngine;
    }

    public async Task Consume(ConsumeContext<CatActionChangedIntegrationEvent> context)
    {
        await _vitalsEngine.HandleActionChangedAsync(context.Message, context.CancellationToken);
    }
}
