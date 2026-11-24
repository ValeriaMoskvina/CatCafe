using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Application.Services;
using CatCafe.CatsBrain.Infrastructure.Messaging;
using CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Application.Services;
using CatCafe.CatsWorker.Infrastructure.Messaging;
using CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CatCafe.E2E.Tests;

public sealed class CrossServiceMessagingEndToEndTests
{
    [Fact]
    public async Task WhenCatCreatedPublishedByServer_BrainAndWorkerConsumeSuccessfully()
    {
        var brainSimulationEngineMock = new Mock<ISimulationEngine>();
        var workerVitalsEngineMock = new Mock<IVitalsEngine>();

        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumer<CatCreatedBrainConsumer>();
                cfg.AddConsumer<CatCreatedConsumer>();
            })
            .AddSingleton(brainSimulationEngineMock.Object)
            .AddSingleton(workerVitalsEngineMock.Object)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var catId = Guid.NewGuid();
        var catCreatedEvent = new CatCreatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            OwnerId: Guid.NewGuid(),
            Name: "Barsik",
            Breed: "British",
            CoatColor: "Grey",
            Gender: "Male",
            Character: "Normal",
            Coefficients: new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
            InitialPosition: new PositionDto(10.0f, 10.0f),
            OccurredOn: DateTimeOffset.UtcNow);

        await harness.Bus.Publish(catCreatedEvent);

        (await harness.Consumed.Any<CatCreatedIntegrationEvent>()).Should().BeTrue();

        var brainConsumerHarness = harness.GetConsumerHarness<CatCreatedBrainConsumer>();
        (await brainConsumerHarness.Consumed.Any<CatCreatedIntegrationEvent>()).Should().BeTrue();

        var workerConsumerHarness = harness.GetConsumerHarness<CatCreatedConsumer>();
        (await workerConsumerHarness.Consumed.Any<CatCreatedIntegrationEvent>()).Should().BeTrue();

        brainSimulationEngineMock.Verify(x => x.HandleCatCreatedAsync(
            It.Is<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(e => e.CatId == catId),
            It.IsAny<CancellationToken>()), Times.Once);

        workerVitalsEngineMock.Verify(x => x.HandleCatCreatedAsync(
            It.Is<CatCreatedIntegrationEvent>(e => e.CatId == catId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhenCatTrajectoryChangedPublishedByBrain_ServerUpdatesRepositoryAndBroadcasts()
    {
        var broadcasterMock = new Mock<ICatEventsBroadcaster>();
        var catRepositoryMock = new Mock<ICatRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var catId = Guid.NewGuid();
        var cat = new Cat(
            catId,
            Guid.NewGuid(),
            "Barsik",
            Gender.Male,
            CoatColor.Grey,
            CatBreed.BritishShorthair,
            CatCharacter.Default(),
            CatCoefficients.Default(),
            DateTimeOffset.UtcNow.AddYears(-1),
            CatStateSnapshot.Initial(),
            new Position(10, 10));

        catRepositoryMock.Setup(x => x.GetByIdAsync(catId, It.IsAny<CancellationToken>())).ReturnsAsync(cat);

        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumer<CatTrajectoryChangedConsumer>();
            })
            .AddSingleton(broadcasterMock.Object)
            .AddSingleton(catRepositoryMock.Object)
            .AddSingleton(unitOfWorkMock.Object)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var trajectoryEvent = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 2,
            Action: "Walk",
            StartPosition: new PositionDto(10.0f, 10.0f),
            TargetPosition: new PositionDto(45.0f, 60.0f),
            Speed: 2.0f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        await harness.Bus.Publish(trajectoryEvent);

        (await harness.Consumed.Any<CatTrajectoryChangedIntegrationEvent>()).Should().BeTrue();

        var consumerHarness = harness.GetConsumerHarness<CatTrajectoryChangedConsumer>();
        (await consumerHarness.Consumed.Any<CatTrajectoryChangedIntegrationEvent>()).Should().BeTrue();

        catRepositoryMock.Verify(x => x.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        broadcasterMock.Verify(x => x.BroadcastCatMovedAsync(It.Is<CatMovementDto>(m => m.MovementVersion == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhenCatDiedPublishedByWorker_BothServerAndBrainConsumeCorrectly()
    {
        var broadcasterMock = new Mock<ICatEventsBroadcaster>();
        var catRepositoryMock = new Mock<ICatRepository>();
        var brainSimulationEngineMock = new Mock<ISimulationEngine>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        var catId = Guid.NewGuid();
        var cat = new Cat(
            catId,
            Guid.NewGuid(),
            "Barsik",
            Gender.Male,
            CoatColor.Grey,
            CatBreed.BritishShorthair,
            CatCharacter.Default(),
            CatCoefficients.Default(),
            DateTimeOffset.UtcNow.AddYears(-1),
            CatStateSnapshot.Initial(),
            new Position(10, 10));

        catRepositoryMock.Setup(x => x.GetByIdAsync(catId, It.IsAny<CancellationToken>())).ReturnsAsync(cat);

        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumer<CatDiedConsumer>();
                cfg.AddConsumer<CatDiedBrainConsumer>();
            })
            .AddSingleton(broadcasterMock.Object)
            .AddSingleton(catRepositoryMock.Object)
            .AddSingleton(brainSimulationEngineMock.Object)
            .AddSingleton(unitOfWorkMock.Object)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var diedEvent = new CatDiedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            DeathTime: DateTimeOffset.UtcNow,
            DeathReason: "Starvation",
            OccurredOn: DateTimeOffset.UtcNow);

        await harness.Bus.Publish(diedEvent);

        (await harness.Consumed.Any<CatDiedIntegrationEvent>()).Should().BeTrue();

        catRepositoryMock.Verify(x => x.UpdateAsync(It.Is<Cat>(c => !c.IsAlive), It.IsAny<CancellationToken>()), Times.Once);
        broadcasterMock.Verify(x => x.BroadcastCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
        brainSimulationEngineMock.Verify(x => x.HandleCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhenCatFedPublishedByServer_RealBrainAndWorkerApplyUnifiedFormulaOnce()
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>()
            .AddSingleton<ISimulationEngine, SimulationEngine>()
            .AddSingleton<ICatVitalsPublisher, RabbitMqVitalsPublisher>()
            .AddSingleton<IVitalsEngine, VitalsEngine>()
            .AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumer<CatCreatedBrainConsumer>();
                cfg.AddConsumer<CatFedBrainConsumer>();
                cfg.AddConsumer<CatCreatedConsumer>();
                cfg.AddConsumer<CatFedConsumer>();
                cfg.AddConsumer<CatVitalsEffectConsumer>();
                cfg.AddConsumer<CatCafe.CatsWorker.Infrastructure.Messaging.Consumers.CatActionChangedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var vitalsEngine = provider.GetRequiredService<IVitalsEngine>();
        var now = DateTimeOffset.UtcNow;
        var catId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        var serverCat = new Cat(
            catId,
            ownerId,
            "Barsik",
            Gender.Male,
            CoatColor.Orange,
            CatBreed.BritishShorthair,
            CatCharacter.FromType(CharacterType.Friendly),
            new CatCoefficients(Tactility: 1.5f, Happiness: 1.2f, Satiety: 1.5f),
            now.AddYears(-1),
            new CatStateSnapshot(health: 100, hunger: 80, happiness: 60),
            new Position(10, 10));

        var serverFeedResult = serverCat.Feed(ownerId, now);
        serverFeedResult.IsSuccess.Should().BeTrue();
        serverCat.State.Hunger.Should().Be(35);
        serverCat.State.Happiness.Should().Be(72);

        await harness.Bus.Publish(new CatCreatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            OwnerId: ownerId,
            Name: "Barsik",
            Breed: "BritishShorthair",
            CoatColor: "Orange",
            Gender: "Male",
            Character: "Friendly",
            Coefficients: new CatCoefficientsDto(1.5f, 1.2f, 1.5f),
            InitialPosition: new PositionDto(10.0f, 10.0f),
            OccurredOn: now));

        (await harness.GetConsumerHarness<CatCreatedBrainConsumer>().Consumed.Any<CatCreatedIntegrationEvent>()).Should().BeTrue();
        (await harness.GetConsumerHarness<CatCreatedConsumer>().Consumed.Any<CatCreatedIntegrationEvent>()).Should().BeTrue();

        await vitalsEngine.HandleVitalsEffectAsync(new CatVitalsEffectIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            ActionId: Guid.NewGuid(),
            Reason: "Setup",
            DeltaHealth: 0,
            DeltaHunger: 80,
            DeltaHappiness: -40,
            OccurredOn: now));

        var feedEventId = Guid.NewGuid();
        await harness.Bus.Publish(new CatFedIntegrationEvent(
            EventId: feedEventId,
            CatId: catId,
            UserId: ownerId,
            OccurredOn: now.AddSeconds(5)));

        (await harness.GetConsumerHarness<CatFedBrainConsumer>().Consumed.Any<CatFedIntegrationEvent>(x => x.Context.Message.EventId == feedEventId)).Should().BeTrue();
        (await harness.GetConsumerHarness<CatFedConsumer>().Consumed.Any<CatFedIntegrationEvent>(x => x.Context.Message.EventId == feedEventId)).Should().BeTrue();
        (await harness.Published.Any<CatActionChangedIntegrationEvent>(x => x.Context.Message.ActorCatId == catId && x.Context.Message.Action == "Eat")).Should().BeTrue();
        (await harness.Published.Any<CatStateUpdatedIntegrationEvent>(x => x.Context.Message.CatId == catId && x.Context.Message.Hunger == 35 && x.Context.Message.Happiness == 72)).Should().BeTrue();

        (await harness.Published.Any<CatVitalsEffectIntegrationEvent>(x => x.Context.Message.Reason == "EatingFood")).Should().BeFalse();

        vitalsEngine.TryGetCat(catId, out var workerCat).Should().BeTrue();
        workerCat!.Hunger.Should().BeApproximately(serverCat.State.Hunger, 0.01);
        workerCat.Happiness.Should().BeApproximately(serverCat.State.Happiness, 0.01);
    }
}
