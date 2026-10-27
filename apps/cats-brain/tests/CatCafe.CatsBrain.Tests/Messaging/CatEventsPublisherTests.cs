using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.CatsBrain.Infrastructure.Messaging;
using CatCafe.Contracts.Events;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.CatsBrain.Tests.Messaging;

public sealed class CatEventsPublisherTests
{
    [Fact]
    public async Task PublishMovementAsync_Should_Publish_CatTrajectoryChangedIntegrationEvent()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness(_ => { });
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var publisher = provider.GetRequiredService<ICatEventsPublisher>();
            var catId = Guid.NewGuid();
            var startedAt = DateTimeOffset.UtcNow;
            var movementEvent = new CatMovementUpdateIntegrationEvent(
                catId,
                1,
                CatActionType.Walk,
                new Position(10.0, 10.0),
                new Position(20.0, 20.0),
                2.5,
                startedAt
            );

            await publisher.PublishMovementAsync(movementEvent);

            (await harness.Published.Any<CatTrajectoryChangedIntegrationEvent>()).Should().BeTrue();
            var publishedMessage = harness.Published.Select<CatTrajectoryChangedIntegrationEvent>().First();
            publishedMessage.Context.Message.CatId.Should().Be(catId);
            publishedMessage.Context.Message.MovementVersion.Should().Be(1);
            publishedMessage.Context.Message.Action.Should().Be("Walk");
            publishedMessage.Context.Message.Speed.Should().Be(2.5f);
            publishedMessage.Context.Message.StartPosition.X.Should().Be(10f);
            publishedMessage.Context.Message.StartPosition.Y.Should().Be(10f);
            publishedMessage.Context.Message.TargetPosition.X.Should().Be(20f);
            publishedMessage.Context.Message.TargetPosition.Y.Should().Be(20f);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PublishActionStartedAsync_Should_Publish_CatActionChangedIntegrationEvent()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness(_ => { });
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var publisher = provider.GetRequiredService<ICatEventsPublisher>();
            var catId = Guid.NewGuid();
            var targetCatId = Guid.NewGuid();
            var startedAt = DateTimeOffset.UtcNow;
            var actionEvent = new CatActionStartedIntegrationEvent(
                catId,
                CatActionType.Fight,
                targetCatId,
                3.0,
                startedAt
            );

            await publisher.PublishActionStartedAsync(actionEvent);

            (await harness.Published.Any<CatActionChangedIntegrationEvent>()).Should().BeTrue();
            var publishedMessage = harness.Published.Select<CatActionChangedIntegrationEvent>().First();
            publishedMessage.Context.Message.ActorCatId.Should().Be(catId);
            publishedMessage.Context.Message.TargetCatId.Should().Be(targetCatId);
            publishedMessage.Context.Message.Action.Should().Be("Fight");
            publishedMessage.Context.Message.EncounterId.Should().Be($"enc_{catId}_{targetCatId}");
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PublishActionEndedAsync_Should_Publish_CatActionChangedIntegrationEvent_With_Stand()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness(_ => { });
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var publisher = provider.GetRequiredService<ICatEventsPublisher>();
            var catId = Guid.NewGuid();
            var endedAt = DateTimeOffset.UtcNow;
            var actionEvent = new CatActionEndedIntegrationEvent(
                catId,
                CatActionType.Fight,
                endedAt
            );

            await publisher.PublishActionEndedAsync(actionEvent);

            (await harness.Published.Any<CatActionChangedIntegrationEvent>()).Should().BeTrue();
            var publishedMessage = harness.Published.Select<CatActionChangedIntegrationEvent>().First();
            publishedMessage.Context.Message.ActorCatId.Should().Be(catId);
            publishedMessage.Context.Message.TargetCatId.Should().Be(Guid.Empty);
            publishedMessage.Context.Message.Action.Should().Be("Stand");
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PublishVitalsEffectAsync_Should_Publish_CatVitalsEffectIntegrationEvent()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness(_ => { });
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var publisher = provider.GetRequiredService<ICatEventsPublisher>();
            var catId = Guid.NewGuid();
            var timestamp = DateTimeOffset.UtcNow;
            var vitalsEvent = new CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent(
                catId,
                "FightDamage",
                -15.0,
                5.0,
                -10.0,
                timestamp
            );

            await publisher.PublishVitalsEffectAsync(vitalsEvent);

            (await harness.Published.Any<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent>()).Should().BeTrue();
            var publishedMessage = harness.Published.Select<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent>().First();
            publishedMessage.Context.Message.CatId.Should().Be(catId);
            publishedMessage.Context.Message.Reason.Should().Be("FightDamage");
            publishedMessage.Context.Message.DeltaHealth.Should().Be(-15);
            publishedMessage.Context.Message.DeltaHunger.Should().Be(5);
            publishedMessage.Context.Message.DeltaHappiness.Should().Be(-10);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PublishDirectEvents_Should_Publish_Successfully()
    {
        var services = new ServiceCollection();
        services.AddMassTransitTestHarness(_ => { });
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var publisher = provider.GetRequiredService<ICatEventsPublisher>();
            var catId = Guid.NewGuid();

            var trajectoryEvent = new CatTrajectoryChangedIntegrationEvent(
                Guid.NewGuid(), catId, 2, "Walk",
                new CatCafe.Contracts.Models.PositionDto(0, 0),
                new CatCafe.Contracts.Models.PositionDto(5, 5),
                1.5f, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

            await publisher.PublishTrajectoryChangedAsync(trajectoryEvent);
            (await harness.Published.Any<CatTrajectoryChangedIntegrationEvent>()).Should().BeTrue();

            var actionEvent = new CatActionChangedIntegrationEvent(
                Guid.NewGuid(), Guid.NewGuid(), "enc1", catId, Guid.NewGuid(), "Fight", 2, DateTimeOffset.UtcNow);

            await publisher.PublishActionChangedAsync(actionEvent);
            (await harness.Published.Any<CatActionChangedIntegrationEvent>()).Should().BeTrue();

            var vitalsEvent = new CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent(
                Guid.NewGuid(), catId, Guid.NewGuid(), "Petting", 5, 0, 10, DateTimeOffset.UtcNow);

            await publisher.PublishVitalsEffectAsync(vitalsEvent);
            (await harness.Published.Any<CatCafe.Contracts.Events.CatVitalsEffectIntegrationEvent>()).Should().BeTrue();
        }
        finally
        {
            await harness.Stop();
        }
    }
}
