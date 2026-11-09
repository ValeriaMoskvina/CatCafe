using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Users.Repositories;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging.Consumers;

public class CatDiedConsumer : IConsumer<CatDiedIntegrationEvent>
{
    private readonly ICatRepository _catRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICatEventsBroadcaster _broadcaster;
    private readonly ILogger<CatDiedConsumer> _logger;
    private readonly IUserRepository? _userRepository;

    public CatDiedConsumer(
        ICatRepository catRepository,
        IUnitOfWork unitOfWork,
        ICatEventsBroadcaster broadcaster,
        ILogger<CatDiedConsumer> logger,
        IUserRepository? userRepository = null)
    {
        _catRepository = catRepository;
        _unitOfWork = unitOfWork;
        _broadcaster = broadcaster;
        _logger = logger;
        _userRepository = userRepository;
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

        if (_userRepository != null)
        {
            var user = await _userRepository.GetByIdAsync(cat.OwnerId, context.CancellationToken);
            if (user != null)
            {
                user.RemoveCat(cat.Id);
                await _userRepository.UpdateAsync(user, context.CancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(context.CancellationToken);
        await _broadcaster.BroadcastCatDiedAsync(message.CatId, context.CancellationToken);
    }
}
