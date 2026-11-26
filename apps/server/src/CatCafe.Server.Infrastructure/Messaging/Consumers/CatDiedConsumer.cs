using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatDiedConsumer(
    ICatRepository catRepository,
    IUnitOfWork unitOfWork,
    ICatEventsBroadcaster broadcaster,
    ILogger<CatDiedConsumer> logger,
    IUserRepository? userRepository = null) : IConsumer<CatDiedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<CatDiedIntegrationEvent> context)
    {
        var message = context.Message;
        const int maxRetries = 3;

        for (var attempt = 1; ; attempt++)
        {
            var cat = await catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
            if (cat is null)
            {
                logger.LogWarning("Cat {CatId} not found for death event.", message.CatId);
                return;
            }

            cat.MarkDead(message.DeathTime);
            await catRepository.UpdateAsync(cat, context.CancellationToken);

            User? user = null;
            if (userRepository != null)
            {
                user = await userRepository.GetByIdAsync(cat.OwnerId, context.CancellationToken);
                if (user != null)
                {
                    user.RemoveCat(cat.Id);
                    await userRepository.UpdateAsync(user, context.CancellationToken);
                }
            }

            try
            {
                await unitOfWork.SaveChangesAsync(context.CancellationToken);
                break;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                cat.ClearDomainEvents();
                user?.ClearDomainEvents();
                unitOfWork.ClearTracking();

                if (ex.Entries.Count == 0 || attempt >= maxRetries)
                {
                    logger.LogWarning(
                        ex,
                        "Concurrency conflict detected while marking Cat {CatId} as dead (attempt {Attempt}/{MaxRetries}).",
                        message.CatId,
                        attempt,
                        maxRetries);
                    return;
                }
            }
        }

        await broadcaster.BroadcastCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
