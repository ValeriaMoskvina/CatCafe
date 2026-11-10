using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;
using CatCafe.CatsWorker.Application.Ports;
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
}
