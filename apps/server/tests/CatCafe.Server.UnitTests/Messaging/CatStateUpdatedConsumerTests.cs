using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatStateUpdatedConsumerTests
{
    private readonly Mock<ICatRepository> _catRepositoryMock;
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly CatStateUpdatedConsumer _consumer;

    public CatStateUpdatedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _consumer = new CatStateUpdatedConsumer(
            _catRepositoryMock.Object,
            _broadcasterMock.Object,
            NullLogger<CatStateUpdatedConsumer>.Instance);
    }

    [Fact]
    public async Task Consume_WhenCatExists_UpdatesCatVitalsAndBroadcastsState()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        var deathTime = DateTimeOffset.UtcNow.AddDays(5);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 85,
            Hunger: 30,
            Happiness: 90,
            Energy: 75,
            DeathTime: deathTime,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.State.Health.Should().Be(85);
        cat.State.Satiety.Should().Be(30);
        cat.State.Happiness.Should().Be(90);
        cat.State.Energy.Should().Be(75);
        cat.State.DeathTime.Should().Be(deathTime);

        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _broadcasterMock.Verify(b => b.BroadcastCatStateUpdatedAsync(
            catId,
            It.Is<CatStateDto>(s =>
                s.Health == 85 &&
                s.Hunger == 30 &&
                s.Happiness == 90 &&
                s.Energy == 75 &&
                s.DeathTime == deathTime),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_WhenCatDoesNotExist_HandlesGracefullyWithoutBroadcasting()
    {
        var catId = Guid.NewGuid();
        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cat?)null);

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 50,
            Hunger: 50,
            Happiness: 50,
            Energy: 50,
            DeathTime: null,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatStateUpdatedAsync(It.IsAny<Guid>(), It.IsAny<CatStateDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Cat CreateTestCat(Guid catId)
    {
        return new Cat(
            id: catId,
            ownerId: Guid.NewGuid(),
            name: "Murzik",
            gender: Gender.Male,
            color: CoatColor.Black,
            breed: CatBreed.BritishShorthair,
            character: CatCharacter.Default(),
            birthday: DateTimeOffset.UtcNow.AddYears(-1),
            initialState: CatStateSnapshot.Initial(DateTimeOffset.UtcNow.AddDays(7)),
            initialPosition: new Position(0, 0));
    }
}
