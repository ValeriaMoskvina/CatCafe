using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Users.Repositories;
using MassTransit;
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
        var cat = await catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            logger.LogWarning("Cat {CatId} not found for death event.", message.CatId);
            return;
        }

        cat.MarkDead(message.DeathTime);
        await catRepository.UpdateAsync(cat, context.CancellationToken);

        if (userRepository != null)
        {
            var user = await userRepository.GetByIdAsync(cat.OwnerId, context.CancellationToken);
            if (user != null)
            {
                user.RemoveCat(cat.Id);
                await userRepository.UpdateAsync(user, context.CancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(context.CancellationToken);
        await broadcaster.BroadcastCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
