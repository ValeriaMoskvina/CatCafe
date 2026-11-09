using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatFedBrainConsumer : IConsumer<CatFedIntegrationEvent>
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly ILogger<CatFedBrainConsumer> _logger;

    public CatFedBrainConsumer(
        ISimulationEngine simulationEngine,
        ILogger<CatFedBrainConsumer> logger)
    {
        _simulationEngine = simulationEngine;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatFedIntegrationEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("Received CatFedIntegrationEvent for cat {CatId} by user {UserId}", message.CatId, message.UserId);

        var appEvent = new UserFeedIntegrationEvent(
            message.CatId,
            message.UserId,
            message.OccurredOn
        );

        await _simulationEngine.HandleUserFeedAsync(appEvent, context.CancellationToken);
    }
}
