using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatTrajectoryChangedConsumer(
    ICatRepository catRepository,
    IUnitOfWork unitOfWork,
    ICatEventsBroadcaster broadcaster,
    ILogger<CatTrajectoryChangedConsumer> logger) : IConsumer<CatTrajectoryChangedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatTrajectoryChangedIntegrationEvent> context)
    {
        var message = context.Message;
        var cat = await catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            logger.LogWarning("Cat {CatId} not found for trajectory update.", message.CatId);
            return;
        }

        if (message.MovementVersion <= cat.MovementVersion)
        {
            logger.LogInformation(
                "Stale trajectory update received for cat {CatId}. Incoming version: {IncomingVersion}, Current version: {CurrentVersion}.",
                message.CatId,
                message.MovementVersion,
                cat.MovementVersion);
            return;
        }

        if (!Enum.TryParse<CatActionType>(message.Action, true, out var actionType))
        {
            actionType = CatActionType.Walk;
        }

        var startPosition = new Position(message.StartPosition.X, message.StartPosition.Y);
        var targetPosition = new Position(message.TargetPosition.X, message.TargetPosition.Y);
        var movement = new CatMovement(
            message.MovementVersion,
            actionType,
            startPosition,
            targetPosition,
            message.Speed,
            message.StartedAt);
        cat.UpdateMovement(movement);
        await catRepository.UpdateAsync(cat, context.CancellationToken);
        await unitOfWork.SaveChangesAsync(context.CancellationToken);

        var movementDto = new CatMovementDto(
            message.MovementVersion,
            message.Action,
            message.StartPosition,
            message.TargetPosition,
            message.Speed,
            message.StartedAt,
            message.CatId,
            System.Diagnostics.Activity.Current?.Id);

        await broadcaster.BroadcastCatMovedAsync(movementDto, context.CancellationToken);
    }
}
