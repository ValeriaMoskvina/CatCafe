using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;

public sealed class CatPettedConsumer : IConsumer<CatPettedIntegrationEvent>
{
    private readonly IVitalsEngine _vitalsEngine;

    public CatPettedConsumer(IVitalsEngine vitalsEngine)
    {
        _vitalsEngine = vitalsEngine;
    }

    public async Task Consume(ConsumeContext<CatPettedIntegrationEvent> context)
    {
        await _vitalsEngine.HandleCatPettedAsync(context.Message, context.CancellationToken);
    }
}
