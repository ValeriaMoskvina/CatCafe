using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatStateUpdatedConsumer : IConsumer<CatStateUpdatedIntegrationEvent>
{
    private readonly ICatRepository _catRepository;
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatStateUpdatedConsumer> _logger;

    public CatStateUpdatedConsumer(
        ICatRepository catRepository,
        ICatEventsBroadcaster broadcaster,
        ILogger<CatStateUpdatedConsumer> logger)
    {
        _catRepository = catRepository;
        _broadcaster = broadcaster;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatStateUpdatedIntegrationEvent> context)
    {
        var message = context.Message;
        var cat = await _catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            _logger.LogWarning("Cat {CatId} not found for state update.", message.CatId);
            return;
        }

        var deathTime = message.DeathTime ?? DateTimeOffset.MaxValue;
        var newState = new CatStateSnapshot(
            satiety: message.Hunger,
            happiness: message.Happiness,
            health: message.Health,
            energy: message.Energy,
            deathTime: deathTime);

        cat.UpdateState(newState);
        await _catRepository.UpdateAsync(cat, context.CancellationToken);

        var stateDto = new CatStateDto(
            message.Health,
            message.Hunger,
            message.Happiness,
            message.Energy,
            message.DeathTime);

        await _broadcaster.BroadcastCatStateUpdatedAsync(message.CatId, stateDto, context.CancellationToken);
    }
}
