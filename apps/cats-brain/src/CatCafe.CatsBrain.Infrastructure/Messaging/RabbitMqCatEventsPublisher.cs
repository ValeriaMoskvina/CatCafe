using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Infrastructure.Messaging;

public class RabbitMqCatEventsPublisher : ICatEventsPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<RabbitMqCatEventsPublisher> _logger;

    public RabbitMqCatEventsPublisher(
        IBus bus,
        ILogger<RabbitMqCatEventsPublisher> logger)
    {
        _publishEndpoint = bus;
        _logger = logger;
    }

    public Task PublishMovementAsync(CatMovementUpdateIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new CatTrajectoryChangedIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            @event.MovementVersion,
            @event.Action.ToString(),
            new PositionDto((float)@event.StartPosition.X, (float)@event.StartPosition.Y),
            new PositionDto((float)@event.TargetPosition.X, (float)@event.TargetPosition.Y),
            (float)@event.Speed,
            @event.StartedAt,
            DateTimeOffset.UtcNow
        );

        return PublishTrajectoryChangedAsync(integrationEvent, cancellationToken);
    }

    public Task PublishActionStartedAsync(CatActionStartedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var actionId = Guid.NewGuid();
        var encounterId = @event.TargetCatId.HasValue ? $"enc_{@event.CatId}_{@event.TargetCatId}" : string.Empty;
        var integrationEvent = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            actionId,
            encounterId,
            @event.CatId,
            @event.TargetCatId ?? Guid.Empty,
            @event.Action.ToString(),
            0,
            @event.StartedAt
        );

        return PublishActionChangedAsync(integrationEvent, cancellationToken);
    }

    public Task PublishActionEndedAsync(CatActionEndedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var actionId = Guid.NewGuid();
        var integrationEvent = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            actionId,
            string.Empty,
            @event.CatId,
            Guid.Empty,
            "Stand",
            0,
            @event.EndedAt
        );

        return PublishActionChangedAsync(integrationEvent, cancellationToken);
    }

    public Task PublishVitalsEffectAsync(CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var integrationEvent = new CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            Guid.NewGuid(),
            @event.Reason,
            (int)Math.Round(@event.DeltaHealth),
            (int)Math.Round(@event.DeltaHunger),
            (int)Math.Round(@event.DeltaHappiness),
            @event.Timestamp
        );

        return PublishVitalsEffectAsync(integrationEvent, cancellationToken);
    }

    public Task PublishTrajectoryChangedAsync(CatTrajectoryChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return _publishEndpoint.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatTrajectoryChanged);
        }, cancellationToken);
    }

    public Task PublishActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return _publishEndpoint.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatActionChanged);
        }, cancellationToken);
    }

    public Task PublishVitalsEffectAsync(CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return _publishEndpoint.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatVitalsEffect);
        }, cancellationToken);
    }
}
