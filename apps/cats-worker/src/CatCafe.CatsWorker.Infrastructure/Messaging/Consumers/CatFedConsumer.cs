using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatFedConsumer : IConsumer<CatFedIntegrationEvent>
{
    private readonly IVitalsEngine _vitalsEngine;

    public CatFedConsumer(IVitalsEngine vitalsEngine)
    {
        _vitalsEngine = vitalsEngine;
    }

    public async Task Consume(ConsumeContext<CatFedIntegrationEvent> context)
    {
        await _vitalsEngine.HandleCatFedAsync(context.Message, context.CancellationToken);
    }
}
