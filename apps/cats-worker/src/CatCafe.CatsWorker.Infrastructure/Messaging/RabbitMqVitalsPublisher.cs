using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

public class RabbitMqVitalsPublisher : ICatVitalsPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public RabbitMqVitalsPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return _publishEndpoint.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatStateUpdated);
        }, cancellationToken);
    }

    public Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return _publishEndpoint.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatDied);
        }, cancellationToken);
    }

    public Task PublishStateUpdatedAsync(Application.Contracts.CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var mapped = new CatStateUpdatedIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            (int)Math.Round(@event.Health),
            (int)Math.Round(@event.Hunger),
            (int)Math.Round(@event.Happiness),
            100,
            null,
            @event.UpdatedAt
        );

        return PublishStateUpdatedAsync(mapped, cancellationToken);
    }

    public Task PublishCatDiedAsync(Application.Contracts.CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var mapped = new CatDiedIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            @event.DiedAt,
            @event.Reason.ToString(),
            @event.DiedAt
        );

        return PublishCatDiedAsync(mapped, cancellationToken);
    }
}
