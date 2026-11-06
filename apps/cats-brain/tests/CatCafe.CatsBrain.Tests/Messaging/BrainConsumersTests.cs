using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.CatsBrain.Tests.Messaging;

public class BrainConsumersTests
{
    [Fact]
    public async Task CatCreatedBrainConsumer_Should_Call_HandleCatCreatedAsync_With_Mapped_Domain_Values()
    {
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(simulationEngineMock.Object);
        services.AddMassTransitTestHarness(x =>
        {
            x.AddConsumer<CatCreatedBrainConsumer>();
        });

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var catId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatCafe.Contracts.Events.CatCreatedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                ownerId,
                "Barsik",
                "British",
                "Gray",
                "Male",
                "Friendly",
                new CatCoefficientsDto(1.5f, 1.2f, 0.8f),
                new PositionDto(10.0f, 10.0f),
                occurredOn
            );

            await harness.Bus.Publish(message);

            (await harness.Consumed.Any<CatCafe.Contracts.Events.CatCreatedIntegrationEvent>()).Should().BeTrue();

            var consumerHarness = harness.GetConsumerHarness<CatCreatedBrainConsumer>();
            (await consumerHarness.Consumed.Any<CatCafe.Contracts.Events.CatCreatedIntegrationEvent>()).Should().BeTrue();

            simulationEngineMock.Verify(x => x.HandleCatCreatedAsync(
                It.Is<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(e =>
                    e.CatId == catId &&
                    e.OwnerId == ownerId &&
                    e.Name == "Barsik" &&
                    e.Breed == "British" &&
                    e.CoatColor == "Gray" &&
                    e.Gender == "Male" &&
                    e.Character == CatCharacter.Friendly &&
                    Math.Abs(e.Coefficients.Tactility - 1.5) < 0.01 &&
                    Math.Abs(e.Coefficients.Happiness - 1.2) < 0.01 &&
                    Math.Abs(e.Coefficients.Satiety - 0.8) < 0.01 &&
                    Math.Abs(e.InitialPosition.X - 10.0) < 0.01 &&
                    Math.Abs(e.InitialPosition.Y - 10.0) < 0.01 &&
                    e.CreatedAt == occurredOn),
                It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task CatCreatedBrainConsumer_Should_Use_Defaults_When_Optional_Fields_Are_Null()
    {
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var consumer = new CatCreatedBrainConsumer(
            simulationEngineMock.Object,
            NullLogger<CatCreatedBrainConsumer>.Instance);

        var catId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var occurredOn = DateTimeOffset.UtcNow;
        var message = new CatCafe.Contracts.Events.CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            catId,
            ownerId,
            "Murka",
            "Siamese",
            "White",
            "Female",
            "UnknownCharacter",
            null!,
            null!,
            occurredOn
        );

        var consumeContextMock = new Mock<ConsumeContext<CatCafe.Contracts.Events.CatCreatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(message);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await consumer.Consume(consumeContextMock.Object);

        simulationEngineMock.Verify(x => x.HandleCatCreatedAsync(
            It.Is<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.Character == CatCharacter.Normal &&
                e.Coefficients.Equals(CatCoefficients.Default) &&
                e.InitialPosition.Equals(Position.DefaultStart)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CatPettedBrainConsumer_Should_Call_HandleUserPetAsync_With_Mapped_Values()
    {
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleUserPetAsync(It.IsAny<UserPetIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(simulationEngineMock.Object);
        services.AddMassTransitTestHarness(x =>
        {
            x.AddConsumer<CatPettedBrainConsumer>();
        });

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var catId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatPettedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                userId,
                occurredOn
            );

            await harness.Bus.Publish(message);

            (await harness.Consumed.Any<CatPettedIntegrationEvent>()).Should().BeTrue();

            var consumerHarness = harness.GetConsumerHarness<CatPettedBrainConsumer>();
            (await consumerHarness.Consumed.Any<CatPettedIntegrationEvent>()).Should().BeTrue();

            simulationEngineMock.Verify(x => x.HandleUserPetAsync(
                It.Is<UserPetIntegrationEvent>(e =>
                    e.CatId == catId &&
                    e.UserId == userId &&
                    e.Timestamp == occurredOn),
                It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task CatDiedBrainConsumer_Should_Call_HandleCatDiedAsync_With_CatId()
    {
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatDiedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(simulationEngineMock.Object);
        services.AddMassTransitTestHarness(x =>
        {
            x.AddConsumer<CatDiedBrainConsumer>();
        });

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var catId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatDiedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                occurredOn,
                "Starvation",
                occurredOn
            );

            await harness.Bus.Publish(message);

            (await harness.Consumed.Any<CatDiedIntegrationEvent>()).Should().BeTrue();

            var consumerHarness = harness.GetConsumerHarness<CatDiedBrainConsumer>();
            (await consumerHarness.Consumed.Any<CatDiedIntegrationEvent>()).Should().BeTrue();

            simulationEngineMock.Verify(x => x.HandleCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task CatFedBrainConsumer_Should_Call_HandleUserFeedAsync_With_Mapped_Values()
    {
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleUserFeedAsync(It.IsAny<UserFeedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(simulationEngineMock.Object);
        services.AddMassTransitTestHarness(x =>
        {
            x.AddConsumer<CatFedBrainConsumer>();
        });

        var provider = services.BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var catId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatFedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                userId,
                occurredOn
            );

            await harness.Bus.Publish(message);

            (await harness.Consumed.Any<CatFedIntegrationEvent>()).Should().BeTrue();

            var consumerHarness = harness.GetConsumerHarness<CatFedBrainConsumer>();
            (await consumerHarness.Consumed.Any<CatFedIntegrationEvent>()).Should().BeTrue();

            simulationEngineMock.Verify(x => x.HandleUserFeedAsync(
                It.Is<UserFeedIntegrationEvent>(e =>
                    e.CatId == catId &&
                    e.UserId == userId &&
                    e.Timestamp == occurredOn),
                It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            await harness.Stop();
        }
    }
}
