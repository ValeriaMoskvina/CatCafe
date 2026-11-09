using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatDiedBrainConsumer : IConsumer<CatDiedIntegrationEvent>
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly ILogger<CatDiedBrainConsumer> _logger;

    public CatDiedBrainConsumer(
        ISimulationEngine simulationEngine,
        ILogger<CatDiedBrainConsumer> logger)
    {
        _simulationEngine = simulationEngine;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatDiedIntegrationEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("Received CatDiedIntegrationEvent for cat {CatId}", message.CatId);
        await _simulationEngine.HandleCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
