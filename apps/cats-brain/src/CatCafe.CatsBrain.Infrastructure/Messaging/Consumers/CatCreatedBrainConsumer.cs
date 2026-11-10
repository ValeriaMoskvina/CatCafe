using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;

public class CatCreatedBrainConsumer(
    ISimulationEngine simulationEngine,
    ILogger<CatCreatedBrainConsumer> logger) : IConsumer<CatCreatedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatCreatedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation("Received CatCreatedIntegrationEvent for cat {CatId} ({Name})", message.CatId, message.Name);

        var character = Enum.TryParse<CatCharacter>(message.Character, true, out var parsedChar)
            ? parsedChar
            : CatCharacter.Normal;

        var coefficients = message.Coefficients != null
            ? new CatCoefficients(message.Coefficients.Tactility, message.Coefficients.Happiness, message.Coefficients.Satiety)
            : CatCoefficients.Default;

        var initialPosition = message.InitialPosition != null
            ? new Position(message.InitialPosition.X, message.InitialPosition.Y)
            : Position.DefaultStart;

        var appEvent = new CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent(
            message.CatId,
            message.OwnerId,
            message.Name,
            message.Breed,
            message.CoatColor,
            message.Gender,
            character,
            coefficients,
            initialPosition,
            message.OccurredOn
        );

        await simulationEngine.HandleCatCreatedAsync(appEvent, context.CancellationToken);
    }
}
