using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatCreatedConsumer(IVitalsEngine vitalsEngine) : IConsumer<CatCreatedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatCreatedIntegrationEvent> context)
    {
        await vitalsEngine.HandleCatCreatedAsync(context.Message, context.CancellationToken);
    }
}
