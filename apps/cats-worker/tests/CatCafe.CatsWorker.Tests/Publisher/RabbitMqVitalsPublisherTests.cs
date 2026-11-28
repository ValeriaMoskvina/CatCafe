using System.Collections.Concurrent;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure;
using CatCafe.CatsWorker.Tests.Fixtures;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CatCafe.CatsWorker.Tests.Publisher;

[Collection("CatsWorkerRabbitMq")]
public class RabbitMqVitalsPublisherTests
{
    private readonly CatsWorkerRabbitMqFixture _fixture;

    public RabbitMqVitalsPublisherTests(CatsWorkerRabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed class CaptureSink
    {
        public ConcurrentBag<CatStateUpdatedIntegrationEvent> States { get; } = new();
        public ConcurrentBag<CatDiedIntegrationEvent> Deaths { get; } = new();
    }

    private sealed class CaptureConsumer(CaptureSink sink)
        : IConsumer<CatStateUpdatedIntegrationEvent>, IConsumer<CatDiedIntegrationEvent>
    {
        public Task Consume(ConsumeContext<CatStateUpdatedIntegrationEvent> context)
        {
            sink.States.Add(context.Message);
            return Task.CompletedTask;
        }

        public Task Consume(ConsumeContext<CatDiedIntegrationEvent> context)
        {
            sink.Deaths.Add(context.Message);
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
                ["RabbitMq:QueueName"] = $"cats-worker.pub-test.{Guid.NewGuid():N}"
            })
            .Build();

        var publisherServices = new ServiceCollection();
        publisherServices.AddLogging();
        publisherServices.AddSingleton(Mock.Of<IVitalsEngine>());
        publisherServices.AddInfrastructure(config);

        var observerServices = new ServiceCollection();
        observerServices.AddLogging();
        observerServices.AddSingleton(sink);
        var spyQueue = $"cats-worker.spy.{Guid.NewGuid():N}";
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
                        s.RoutingKey = "cat.state.*";
                    });
                    e.Bind("catcafe.events", s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = "cat.died";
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
    public async Task PublishStateUpdatedAsync_PublishesToRealRabbitMq()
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
                var publisher = publisherProvider.GetRequiredService<ICatVitalsPublisher>();
                var @event = new CatStateUpdatedIntegrationEvent(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    100,
                    20,
                    90,
                    100,
                    DateTimeOffset.UtcNow.AddHours(2),
                    DateTimeOffset.UtcNow);

                await publisher.PublishStateUpdatedAsync(@event);

                await WaitUntilAsync(() => sink.States.Any(s => s.CatId == @event.CatId), TimeSpan.FromSeconds(10));
                var captured = sink.States.First(s => s.CatId == @event.CatId);
                Assert.Equal(100, captured.Health);
                Assert.Equal(20, captured.Hunger);
            }
            finally
            {
                await pubBus.StopAsync();
                await obsBus.StopAsync();
            }
        }
    }

    [Fact]
    public async Task PublishCatDiedAsync_PublishesToRealRabbitMq()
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
                var publisher = publisherProvider.GetRequiredService<ICatVitalsPublisher>();
                var @event = new CatDiedIntegrationEvent(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow,
                    "Starvation",
                    DateTimeOffset.UtcNow);

                await publisher.PublishCatDiedAsync(@event);

                await WaitUntilAsync(() => sink.Deaths.Any(d => d.CatId == @event.CatId), TimeSpan.FromSeconds(10));
                var captured = sink.Deaths.First(d => d.CatId == @event.CatId);
                Assert.Equal("Starvation", captured.DeathReason);
            }
            finally
            {
                await pubBus.StopAsync();
                await obsBus.StopAsync();
            }
        }
    }
}
