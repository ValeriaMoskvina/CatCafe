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
}
