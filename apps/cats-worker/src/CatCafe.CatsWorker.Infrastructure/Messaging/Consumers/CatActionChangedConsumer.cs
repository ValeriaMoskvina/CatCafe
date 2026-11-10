using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatActionChangedConsumer(IVitalsEngine vitalsEngine) : IConsumer<CatActionChangedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatActionChangedIntegrationEvent> context)
    {
        await vitalsEngine.HandleActionChangedAsync(context.Message, context.CancellationToken);
    }
}
