using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatStateUpdatedConsumer : IConsumer<CatStateUpdatedIntegrationEvent>
{
    private readonly ICatRepository _catRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatStateUpdatedConsumer> _logger;

    public CatStateUpdatedConsumer(
        ICatRepository catRepository,
        IUnitOfWork unitOfWork,
        ICatEventsBroadcaster broadcaster,
        ILogger<CatStateUpdatedConsumer> logger)
    {
        _catRepository = catRepository;
        _unitOfWork = unitOfWork;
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

        var newState = new CatStateSnapshot(
            health: message.Health,
            hunger: message.Hunger,
            happiness: message.Happiness,
            deathTime: message.DeathTime ?? default);

        cat.UpdateState(newState);
        await _catRepository.UpdateAsync(cat, context.CancellationToken);
        await _unitOfWork.SaveChangesAsync(context.CancellationToken);

        var stateDto = new CatStateDto(
            message.Health,
            message.Hunger,
            message.Happiness,
            message.Energy,
            message.DeathTime);

        await _broadcaster.BroadcastCatStateUpdatedAsync(message.CatId, stateDto, context.CancellationToken);
    }
}
