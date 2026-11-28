using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using MassTransit;
using Microsoft.EntityFrameworkCore;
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

        if (!Enum.TryParse<CatActionType>(message.Action, true, out var actionType))
        {
            actionType = CatActionType.Walk;
        }

        const int maxRetries = 3;
        for (var attempt = 1; ; attempt++)
        {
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

            try
            {
                await unitOfWork.SaveChangesAsync(context.CancellationToken);
                break;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                cat.ClearDomainEvents();
                unitOfWork.ClearTracking();

                if (ex.Entries.Count == 0 || attempt >= maxRetries)
                {
                    logger.LogWarning(
                        ex,
                        "Concurrency conflict detected while updating trajectory for Cat {CatId} (attempt {Attempt}/{MaxRetries}).",
                        message.CatId,
                        attempt,
                        maxRetries);
                    return;
                }
            }
        }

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
