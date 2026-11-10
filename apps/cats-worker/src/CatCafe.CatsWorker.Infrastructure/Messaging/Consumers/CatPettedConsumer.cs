using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatPettedConsumer(IVitalsEngine vitalsEngine) : IConsumer<CatPettedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatPettedIntegrationEvent> context)
    {
        await vitalsEngine.HandleCatPettedAsync(context.Message, context.CancellationToken);
    }
}
