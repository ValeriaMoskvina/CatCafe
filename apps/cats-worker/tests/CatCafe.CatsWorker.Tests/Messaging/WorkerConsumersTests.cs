using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure;
using CatCafe.CatsWorker.Tests.Fixtures;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CatCafe.CatsWorker.Tests.Messaging;

[Collection("CatsWorkerRabbitMq")]
public class WorkerConsumersTests
{
    private readonly CatsWorkerRabbitMqFixture _fixture;

    public WorkerConsumersTests(CatsWorkerRabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    private ServiceProvider BuildWorkerProvider(IVitalsEngine vitalsEngine, string queueName)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = _fixture.HostName,
                ["RabbitMq:Port"] = _fixture.Port.ToString(),
                ["RabbitMq:UserName"] = _fixture.UserName,
                ["RabbitMq:Password"] = _fixture.Password,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = queueName
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(vitalsEngine);
        services.AddInfrastructure(config);
        return services.BuildServiceProvider(true);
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
    public async Task CatCreatedConsumer_ConsumesFromRealRabbitMq_AndDelegatesToEngine()
    {
        CatCreatedIntegrationEvent? captured = null;
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        vitalsEngineMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatCreatedIntegrationEvent, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildWorkerProvider(vitalsEngineMock.Object, $"cats-worker.events.{Guid.NewGuid():N}");
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var message = new CatCreatedIntegrationEvent(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Whiskers", "Siamese", "Siamese", "Male", "Friendly",
                new CatCoefficientsDto(1.0f, 1.2f, 1.1f),
                new PositionDto(10.0f, 10.0f),
                DateTimeOffset.UtcNow);

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatCreated);

            await WaitUntilAsync(() => captured != null, TimeSpan.FromSeconds(10));
            Assert.NotNull(captured);
            Assert.Equal(message.CatId, captured!.CatId);
        }
        finally
        {
            await bus.StopAsync();
        }
    }

    [Fact]
    public async Task CatFedAndPettedConsumers_ConsumeFromRealRabbitMq_AndDelegateToEngine()
    {
        CatFedIntegrationEvent? capturedFed = null;
        CatPettedIntegrationEvent? capturedPetted = null;
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        vitalsEngineMock
            .Setup(x => x.HandleCatFedAsync(It.IsAny<CatFedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatFedIntegrationEvent, CancellationToken>((e, _) => capturedFed = e)
            .Returns(Task.CompletedTask);
        vitalsEngineMock
            .Setup(x => x.HandleCatPettedAsync(It.IsAny<CatPettedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatPettedIntegrationEvent, CancellationToken>((e, _) => capturedPetted = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildWorkerProvider(vitalsEngineMock.Object, $"cats-worker.events.{Guid.NewGuid():N}");
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var fed = new CatFedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
            var petted = new CatPettedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

            await _fixture.PublishToTopicAsync(fed, EventRoutingKeys.CatFed);
            await _fixture.PublishToTopicAsync(petted, EventRoutingKeys.CatPetted);

            await WaitUntilAsync(() => capturedFed != null && capturedPetted != null, TimeSpan.FromSeconds(10));
            Assert.Equal(fed.CatId, capturedFed!.CatId);
            Assert.Equal(petted.CatId, capturedPetted!.CatId);
        }
        finally
        {
            await bus.StopAsync();
        }
    }

    [Fact]
    public async Task CatVitalsEffectAndActionChangedConsumers_ConsumeFromRealRabbitMq()
    {
        CatVitalsEffectIntegrationEvent? capturedEffect = null;
        CatActionChangedIntegrationEvent? capturedAction = null;
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        vitalsEngineMock
            .Setup(x => x.HandleVitalsEffectAsync(It.IsAny<CatVitalsEffectIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatVitalsEffectIntegrationEvent, CancellationToken>((e, _) => capturedEffect = e)
            .Returns(Task.CompletedTask);
        vitalsEngineMock
            .Setup(x => x.HandleActionChangedAsync(It.IsAny<CatActionChangedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatActionChangedIntegrationEvent, CancellationToken>((e, _) => capturedAction = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildWorkerProvider(vitalsEngineMock.Object, $"cats-worker.events.{Guid.NewGuid():N}");
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var effect = new CatVitalsEffectIntegrationEvent(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "FightDamage", -15, 5, -10, DateTimeOffset.UtcNow);
            var action = new CatActionChangedIntegrationEvent(
                Guid.NewGuid(), Guid.NewGuid(), "enc-1", Guid.NewGuid(), Guid.NewGuid(), "Fight", 1, DateTimeOffset.UtcNow);

            await _fixture.PublishToTopicAsync(effect, EventRoutingKeys.CatVitalsEffect);
            await _fixture.PublishToTopicAsync(action, EventRoutingKeys.CatActionChanged);

            await WaitUntilAsync(() => capturedEffect != null && capturedAction != null, TimeSpan.FromSeconds(10));
            Assert.Equal(effect.ActionId, capturedEffect!.ActionId);
            Assert.Equal(action.ActionId, capturedAction!.ActionId);
        }
        finally
        {
            await bus.StopAsync();
        }
    }
}
