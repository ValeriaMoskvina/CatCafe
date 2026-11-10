using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatDiedBrainConsumer(
    ISimulationEngine simulationEngine,
    ILogger<CatDiedBrainConsumer> logger) : IConsumer<CatDiedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatDiedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation("Received CatDiedIntegrationEvent for cat {CatId}", message.CatId);
        await simulationEngine.HandleCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
