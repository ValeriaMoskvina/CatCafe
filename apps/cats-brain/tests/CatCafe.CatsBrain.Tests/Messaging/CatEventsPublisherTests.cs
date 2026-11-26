using System.Collections.Concurrent;
using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.CatsBrain.Infrastructure;
using CatCafe.CatsBrain.Tests.Fixtures;
using CatCafe.Contracts.Events;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CatCafe.CatsBrain.Tests.Messaging;

[Collection("CatsBrainRabbitMq")]
public class CatEventsPublisherTests
{
    private readonly CatsBrainRabbitMqFixture _fixture;

    public CatEventsPublisherTests(CatsBrainRabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed class CaptureSink
    {
        public ConcurrentBag<CatTrajectoryChangedIntegrationEvent> Trajectories { get; } = new();
        public ConcurrentBag<CatActionChangedIntegrationEvent> Actions { get; } = new();
        public ConcurrentBag<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent> VitalsEffects { get; } = new();
    }

    private sealed class CaptureConsumer(CaptureSink sink)
        : IConsumer<CatTrajectoryChangedIntegrationEvent>,
          IConsumer<CatActionChangedIntegrationEvent>,
          IConsumer<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent>
    {
        public Task Consume(ConsumeContext<CatTrajectoryChangedIntegrationEvent> context)
        {
            sink.Trajectories.Add(context.Message);
            return Task.CompletedTask;
        }

        public Task Consume(ConsumeContext<CatActionChangedIntegrationEvent> context)
        {
            sink.Actions.Add(context.Message);
            return Task.CompletedTask;
        }

        public Task Consume(ConsumeContext<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent> context)
        {
            sink.VitalsEffects.Add(context.Message);
            return Task.CompletedTask;
        }
    }

    private (ServiceProvider PublisherProvider, ServiceProvider ObserverProvider, CaptureSink Sink) BuildProviders()
    {
        var sink = new CaptureSink();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = _fixture.HostName,
                ["RabbitMq:Port"] = _fixture.Port.ToString(),
                ["RabbitMq:UserName"] = _fixture.UserName,
                ["RabbitMq:Password"] = _fixture.Password,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = $"cats-brain.pub-test.{Guid.NewGuid():N}"
            })
            .Build();

        var publisherServices = new ServiceCollection();
        publisherServices.AddLogging();
        publisherServices.AddSingleton(Mock.Of<ISimulationEngine>());
        publisherServices.AddInfrastructure(config);

        var observerServices = new ServiceCollection();
        observerServices.AddLogging();
        observerServices.AddSingleton(sink);
        var spyQueue = $"cats-brain.spy.{Guid.NewGuid():N}";
        observerServices.AddMassTransit(x =>
        {
            x.AddConsumer<CaptureConsumer>();
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(_fixture.HostName, (ushort)_fixture.Port, "/", h =>
                {
                    h.Username(_fixture.UserName);
                    h.Password(_fixture.Password);
                });

                cfg.ReceiveEndpoint(spyQueue, e =>
                {
                    e.ConfigureConsumeTopology = false;
                    e.AutoDelete = true;
                    e.Bind("catcafe.events", s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = "cat.movement.*";
                    });
                    e.Bind("catcafe.events", s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = "cat.vitals.effect";
                    });
                    e.ConfigureConsumer<CaptureConsumer>(context);
                });
            });
        });

        return (publisherServices.BuildServiceProvider(true), observerServices.BuildServiceProvider(true), sink);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return;
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task PublishMovementAsync_Should_Publish_CatTrajectoryChangedIntegrationEvent_ToRealRabbitMq()
    {
        var (publisherProvider, observerProvider, sink) = BuildProviders();
        await using (publisherProvider)
        await using (observerProvider)
        {
            var pubBus = publisherProvider.GetRequiredService<IBusControl>();
            var obsBus = observerProvider.GetRequiredService<IBusControl>();
            await obsBus.StartAsync();
            await pubBus.StartAsync();

            try
            {
                var publisher = publisherProvider.GetRequiredService<ICatEventsPublisher>();
                var catId = Guid.NewGuid();
                var movementEvent = new CatMovementUpdateIntegrationEvent(
                    catId,
                    1,
                    CatActionType.Walk,
                    new Position(10.0, 10.0),
                    new Position(20.0, 20.0),
                    2.5,
                    DateTimeOffset.UtcNow);

                await publisher.PublishMovementAsync(movementEvent);

                await WaitUntilAsync(() => sink.Trajectories.Any(m => m.CatId == catId), TimeSpan.FromSeconds(10));
                var published = sink.Trajectories.First(m => m.CatId == catId);
                published.MovementVersion.Should().Be(1);
                published.Action.Should().Be("Walk");
                published.Speed.Should().Be(2.5f);
                published.StartPosition.X.Should().Be(10f);
                published.TargetPosition.X.Should().Be(20f);
            }
            finally
            {
                await pubBus.StopAsync();
                await obsBus.StopAsync();
            }
        }
    }

    [Fact]
    public async Task PublishActionAndVitalsEvents_Should_Publish_ToRealRabbitMq()
    {
        var (publisherProvider, observerProvider, sink) = BuildProviders();
        await using (publisherProvider)
        await using (observerProvider)
        {
            var pubBus = publisherProvider.GetRequiredService<IBusControl>();
            var obsBus = observerProvider.GetRequiredService<IBusControl>();
            await obsBus.StartAsync();
            await pubBus.StartAsync();

            try
            {
                var publisher = publisherProvider.GetRequiredService<ICatEventsPublisher>();
                var catId = Guid.NewGuid();
                var targetCatId = Guid.NewGuid();

                await publisher.PublishActionStartedAsync(new CatActionStartedIntegrationEvent(
                    catId, CatActionType.Fight, targetCatId, 3.0, DateTimeOffset.UtcNow));

                await publisher.PublishActionEndedAsync(new CatActionEndedIntegrationEvent(
                    catId, CatActionType.Fight, DateTimeOffset.UtcNow));

                await publisher.PublishVitalsEffectAsync(new CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent(
                    catId, "FightDamage", -15.0, 5.0, -10.0, DateTimeOffset.UtcNow));

                await WaitUntilAsync(
                    () => sink.Actions.Count(a => a.ActorCatId == catId) >= 2 &&
                          sink.VitalsEffects.Any(v => v.CatId == catId),
                    TimeSpan.FromSeconds(10));

                sink.Actions.Should().Contain(a => a.ActorCatId == catId && a.Action == "Fight" && a.EncounterId == $"enc_{catId}_{targetCatId}");
                sink.Actions.Should().Contain(a => a.ActorCatId == catId && a.Action == "Stand");
                sink.VitalsEffects.Should().Contain(v => v.CatId == catId && v.Reason == "FightDamage" && v.DeltaHealth == -15);
            }
            finally
            {
                await pubBus.StopAsync();
                await obsBus.StopAsync();
            }
        }
    }
}
