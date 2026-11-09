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

public class CatTrajectoryChangedConsumer : IConsumer<CatTrajectoryChangedIntegrationEvent>
{
    private readonly ICatRepository _catRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatTrajectoryChangedConsumer> _logger;

    public CatTrajectoryChangedConsumer(
        ICatRepository catRepository,
        IUnitOfWork unitOfWork,
        ICatEventsBroadcaster broadcaster,
        ILogger<CatTrajectoryChangedConsumer> logger)
    {
        _catRepository = catRepository;
        _unitOfWork = unitOfWork;
        _broadcaster = broadcaster;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CatTrajectoryChangedIntegrationEvent> context)
    {
        var message = context.Message;
        var cat = await _catRepository.GetByIdAsync(message.CatId, context.CancellationToken);
        if (cat is null)
        {
            _logger.LogWarning("Cat {CatId} not found for trajectory update.", message.CatId);
            return;
        }

        if (message.MovementVersion <= cat.MovementVersion)
        {
            _logger.LogInformation(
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

        var targetPosition = new Position(message.TargetPosition.X, message.TargetPosition.Y);
        cat.UpdateMovement(targetPosition, actionType, message.MovementVersion);
        await _catRepository.UpdateAsync(cat, context.CancellationToken);
        await _unitOfWork.SaveChangesAsync(context.CancellationToken);

        var movementDto = new CatMovementDto(
            message.MovementVersion,
            message.Action,
            message.StartPosition,
            message.TargetPosition,
            message.Speed,
            message.StartedAt,
            message.CatId);

        await _broadcaster.BroadcastCatMovedAsync(movementDto, context.CancellationToken);
    }
}
