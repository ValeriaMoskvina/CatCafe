using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatStateUpdatedConsumer(
    ICatRepository catRepository,
    IUnitOfWork unitOfWork,
    ICatEventsBroadcaster broadcaster,
    ILogger<CatStateUpdatedConsumer> logger) : IConsumer<CatStateUpdatedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatStateUpdatedIntegrationEvent> context)
    {
        var message = context.Message;
        var cat = await catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            logger.LogWarning("Cat {CatId} not found for state update.", message.CatId);
            return;
        }

        if (!cat.IsAlive)
        {
            logger.LogInformation("Ignoring state update for already dead cat {CatId}.", message.CatId);
            return;
        }

        if (cat.IsStateUpdateStale(message.OccurredOn))
        {
            logger.LogInformation(
                "Ignoring stale state update for cat {CatId}. Incoming OccurredOn: {IncomingOccurredOn}, LastStateUpdatedAtUtc: {LastStateUpdatedAtUtc}.",
                message.CatId,
                message.OccurredOn,
                cat.LastStateUpdatedAtUtc);
            return;
        }

        var newState = new CatStateSnapshot(
            health: message.Health,
            hunger: message.Hunger,
            happiness: message.Happiness,
            deathTime: message.DeathTime ?? default);

        cat.UpdateState(newState, message.OccurredOn);
        await catRepository.UpdateAsync(cat, context.CancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(
                ex,
                "Concurrency conflict detected while applying background vitals update for Cat {CatId}. User interaction or concurrent update took precedence.",
                message.CatId);
            return;
        }

        var stateDto = new CatStateDto(
            message.Health,
            message.Hunger,
            message.Happiness,
            message.Energy,
            message.DeathTime);

        await broadcaster.BroadcastCatStateUpdatedAsync(message.CatId, stateDto, context.CancellationToken);
    }
}
