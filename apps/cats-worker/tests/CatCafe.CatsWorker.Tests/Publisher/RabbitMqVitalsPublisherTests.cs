using CatCafe.CatsWorker.Infrastructure.Messaging;
using CatCafe.Contracts.Events;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.CatsWorker.Tests.Publisher;

public class RabbitMqVitalsPublisherTests
{
    [Fact]
    public async Task PublishStateUpdatedAsync_PublishesToEndpoint()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness()
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var publisher = new RabbitMqVitalsPublisher(harness.Bus);

        var @event = new CatStateUpdatedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100,
            20,
            90,
            100,
            DateTimeOffset.UtcNow.AddHours(2),
            DateTimeOffset.UtcNow
        );

        await publisher.PublishStateUpdatedAsync(@event);

        Assert.True(await harness.Published.Any<CatStateUpdatedIntegrationEvent>(
            x => x.Context.Message.CatId == @event.CatId &&
                 x.Context.Message.Health == 100 &&
                 x.Context.Message.Hunger == 20));
    }

    [Fact]
    public async Task PublishCatDiedAsync_PublishesToEndpoint()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness()
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var publisher = new RabbitMqVitalsPublisher(harness.Bus);

        var @event = new CatDiedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Starvation",
            DateTimeOffset.UtcNow
        );

        await publisher.PublishCatDiedAsync(@event);

        Assert.True(await harness.Published.Any<CatDiedIntegrationEvent>(
            x => x.Context.Message.CatId == @event.CatId &&
                 x.Context.Message.DeathReason == "Starvation"));
    }

    [Fact]
    public async Task PublishStateUpdatedAsync_LocalContract_MapsAndPublishes()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness()
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var publisher = new RabbitMqVitalsPublisher(harness.Bus);

        var localEvent = new Application.Contracts.CatStateUpdatedIntegrationEvent(
            Guid.NewGuid(),
            95.5,
            10.2,
            80.0,
            DateTimeOffset.UtcNow
        );

        await publisher.PublishStateUpdatedAsync(localEvent);

        Assert.True(await harness.Published.Any<CatStateUpdatedIntegrationEvent>(
            x => x.Context.Message.CatId == localEvent.CatId &&
                 x.Context.Message.Health == 96));
    }

    [Fact]
    public async Task PublishCatDiedAsync_LocalContract_MapsAndPublishes()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness()
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var publisher = new RabbitMqVitalsPublisher(harness.Bus);

        var localEvent = new Application.Contracts.CatDiedIntegrationEvent(
            Guid.NewGuid(),
            Domain.Enums.DeathReason.Depression,
            DateTimeOffset.UtcNow
        );

        await publisher.PublishCatDiedAsync(localEvent);

        Assert.True(await harness.Published.Any<CatDiedIntegrationEvent>(
            x => x.Context.Message.CatId == localEvent.CatId &&
                 x.Context.Message.DeathReason == "Depression"));
    }
}
