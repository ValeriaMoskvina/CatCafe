using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatPettedBrainConsumer : IConsumer<CatPettedIntegrationEvent>
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly ILogger<CatPettedBrainConsumer> _logger;

    public CatPettedBrainConsumer(
        ISimulationEngine simulationEngine,
        ILogger<CatPettedBrainConsumer> logger)
    {
        _simulationEngine = simulationEngine;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatPettedIntegrationEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("Received CatPettedIntegrationEvent for cat {CatId} by user {UserId}", message.CatId, message.UserId);

        var appEvent = new UserPetIntegrationEvent(
            message.CatId,
            message.UserId,
            message.OccurredOn
        );

        await _simulationEngine.HandleUserPetAsync(appEvent, context.CancellationToken);
    }
}
