using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CatCafe.CatsWorker.Tests.Messaging;

public class WorkerConsumersTests
{
    [Fact]
    public async Task CatCreatedConsumer_ConsumesEvent_AndDelegatesToEngine()
    {
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        await using var provider = new ServiceCollection()
            .AddSingleton(vitalsEngineMock.Object)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatCreatedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var message = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Whiskers",
            "Siam",
            "Seal Point",
            "Male",
            "Playful",
            new CatCoefficientsDto(1.0f, 1.2f, 1.1f),
            new PositionDto(10.0f, 10.0f),
            DateTimeOffset.UtcNow
        );

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<CatCreatedIntegrationEvent>());
        var consumerHarness = harness.GetConsumerHarness<CatCreatedConsumer>();
        Assert.True(await consumerHarness.Consumed.Any<CatCreatedIntegrationEvent>());

        vitalsEngineMock.Verify(x => x.HandleCatCreatedAsync(
            It.Is<CatCreatedIntegrationEvent>(e => e.CatId == message.CatId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CatFedConsumer_ConsumesEvent_AndDelegatesToEngine()
    {
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        await using var provider = new ServiceCollection()
            .AddSingleton(vitalsEngineMock.Object)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatFedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var message = new CatFedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow
        );

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<CatFedIntegrationEvent>());
        var consumerHarness = harness.GetConsumerHarness<CatFedConsumer>();
        Assert.True(await consumerHarness.Consumed.Any<CatFedIntegrationEvent>());

        vitalsEngineMock.Verify(x => x.HandleCatFedAsync(
            It.Is<CatFedIntegrationEvent>(e => e.CatId == message.CatId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CatPettedConsumer_ConsumesEvent_AndDelegatesToEngine()
    {
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        await using var provider = new ServiceCollection()
            .AddSingleton(vitalsEngineMock.Object)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatPettedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var message = new CatPettedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow
        );

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<CatPettedIntegrationEvent>());
        var consumerHarness = harness.GetConsumerHarness<CatPettedConsumer>();
        Assert.True(await consumerHarness.Consumed.Any<CatPettedIntegrationEvent>());

        vitalsEngineMock.Verify(x => x.HandleCatPettedAsync(
            It.Is<CatPettedIntegrationEvent>(e => e.CatId == message.CatId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CatVitalsEffectConsumer_ConsumesEvent_AndDelegatesToEngine()
    {
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        await using var provider = new ServiceCollection()
            .AddSingleton(vitalsEngineMock.Object)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatVitalsEffectConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var message = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "FightDamage",
            -15,
            5,
            -10,
            DateTimeOffset.UtcNow
        );

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<CatVitalsEffectIntegrationEvent>());
        var consumerHarness = harness.GetConsumerHarness<CatVitalsEffectConsumer>();
        Assert.True(await consumerHarness.Consumed.Any<CatVitalsEffectIntegrationEvent>());

        vitalsEngineMock.Verify(x => x.HandleVitalsEffectAsync(
            It.Is<CatVitalsEffectIntegrationEvent>(e => e.CatId == message.CatId && e.ActionId == message.ActionId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CatActionChangedConsumer_ConsumesEvent_AndDelegatesToEngine()
    {
        var vitalsEngineMock = new Mock<IVitalsEngine>();
        await using var provider = new ServiceCollection()
            .AddSingleton(vitalsEngineMock.Object)
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatActionChangedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var message = new CatActionChangedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "enc-1",
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Fight",
            1,
            DateTimeOffset.UtcNow
        );

        await harness.Bus.Publish(message);

        Assert.True(await harness.Consumed.Any<CatActionChangedIntegrationEvent>());
        var consumerHarness = harness.GetConsumerHarness<CatActionChangedConsumer>();
        Assert.True(await consumerHarness.Consumed.Any<CatActionChangedIntegrationEvent>());

        vitalsEngineMock.Verify(x => x.HandleActionChangedAsync(
            It.Is<CatActionChangedIntegrationEvent>(e => e.ActionId == message.ActionId && e.Action == "Fight"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
