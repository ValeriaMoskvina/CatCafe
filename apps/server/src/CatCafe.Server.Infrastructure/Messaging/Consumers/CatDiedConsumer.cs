using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatDiedConsumer : IConsumer<CatDiedIntegrationEvent>
{
    private readonly ICatRepository _catRepository;
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatDiedConsumer> _logger;

    public CatDiedConsumer(
        ICatRepository catRepository,
        ICatEventsBroadcaster broadcaster,
        ILogger<CatDiedConsumer> logger)
    {
        _catRepository = catRepository;
        _broadcaster = broadcaster;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatDiedIntegrationEvent> context)
    {
        var message = context.Message;
        var cat = await _catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            _logger.LogWarning("Cat {CatId} not found for death event.", message.CatId);
            return;
        }

        cat.MarkDead(message.DeathTime);
        await _catRepository.UpdateAsync(cat, context.CancellationToken);

        await _broadcaster.BroadcastCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
