using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatPettedBrainConsumer(
    ISimulationEngine simulationEngine,
    ILogger<CatPettedBrainConsumer> logger) : IConsumer<CatPettedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatPettedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation("Received CatPettedIntegrationEvent for cat {CatId} by user {UserId}", message.CatId, message.UserId);

        var appEvent = new UserPetIntegrationEvent(
            message.CatId,
            message.UserId,
            message.OccurredOn
        );

        await simulationEngine.HandleUserPetAsync(appEvent, context.CancellationToken);
    }
}
