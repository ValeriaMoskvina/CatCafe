using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatActionChangedConsumer(
    ICatEventsBroadcaster broadcaster,
    ILogger<CatActionChangedConsumer> logger) : IConsumer<CatActionChangedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatActionChangedIntegrationEvent> context)
    {
        var message = context.Message;
        logger.LogInformation(
            "Broadcasting action started: ActionId {ActionId}, Action {Action}, ActorCatId {ActorCatId}, TargetCatId {TargetCatId}.",
            message.ActionId,
            message.Action,
            message.ActorCatId,
            message.TargetCatId);

        var actionDto = new CatActionDto(
            message.ActionId,
            message.EncounterId,
            message.ActorCatId,
            message.TargetCatId,
            message.Action,
            message.MovementVersion);

        await broadcaster.BroadcastCatActionStartedAsync(actionDto, context.CancellationToken);
    }
}
