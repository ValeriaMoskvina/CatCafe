using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using MassTransit;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

public class RabbitMqVitalsPublisher(IBus bus) : ICatVitalsPublisher
{
    public Task PublishStateUpdatedAsync(CatStateUpdatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return bus.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatStateUpdated);
        }, cancellationToken);
    }

    public Task PublishCatDiedAsync(CatDiedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        return bus.Publish(@event, context =>
        {
            context.SetRoutingKey(EventRoutingKeys.CatDied);
        }, cancellationToken);
    }
}
