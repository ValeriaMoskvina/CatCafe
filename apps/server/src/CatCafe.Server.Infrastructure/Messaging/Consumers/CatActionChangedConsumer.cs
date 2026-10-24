using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatActionChangedConsumer : IConsumer<CatActionChangedIntegrationEvent>
{
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatActionChangedConsumer> _logger;

    public CatActionChangedConsumer(
        ICatEventsBroadcaster broadcaster,
        ILogger<CatActionChangedConsumer> logger)
    {
        _broadcaster = broadcaster;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatActionChangedIntegrationEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation(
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

        await _broadcaster.BroadcastCatActionStartedAsync(actionDto, context.CancellationToken);
    }
}
