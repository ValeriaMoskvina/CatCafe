using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatCreatedConsumer : IConsumer<CatCreatedIntegrationEvent>
{
    private readonly IVitalsEngine _vitalsEngine;

    public CatCreatedConsumer(IVitalsEngine vitalsEngine)
    {
        _vitalsEngine = vitalsEngine;
    }

    public async Task Consume(ConsumeContext<CatCreatedIntegrationEvent> context)
    {
        await _vitalsEngine.HandleCatCreatedAsync(context.Message, context.CancellationToken);
    }
}
