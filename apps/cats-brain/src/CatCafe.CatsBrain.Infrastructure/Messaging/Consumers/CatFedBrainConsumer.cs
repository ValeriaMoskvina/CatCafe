using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatFedBrainConsumer(
    ISimulationEngine simulationEngine,
    ILogger<CatFedBrainConsumer> logger) : IConsumer<CatFedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatFedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation("Received CatFedIntegrationEvent for cat {CatId} by user {UserId}", message.CatId, message.UserId);

        var appEvent = new UserFeedIntegrationEvent(
            message.CatId,
            message.UserId,
            message.OccurredOn
        );

        await simulationEngine.HandleUserFeedAsync(appEvent, context.CancellationToken);
    }
}
