using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatFedConsumer(IVitalsEngine vitalsEngine) : IConsumer<CatFedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatFedIntegrationEvent> context)
    {
        await vitalsEngine.HandleCatFedAsync(context.Message, context.CancellationToken);
    }
}
