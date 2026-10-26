using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatTrajectoryChangedConsumerTests
{
    private readonly Mock<ICatRepository> _catRepositoryMock;
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly CatTrajectoryChangedConsumer _consumer;

    public CatTrajectoryChangedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _consumer = new CatTrajectoryChangedConsumer(
            _catRepositoryMock.Object,
            _broadcasterMock.Object,
            NullLogger<CatTrajectoryChangedConsumer>.Instance);
    }

    [Fact]
    public async Task Consume_WhenCatExistsAndNewerVersion_UpdatesCatAndBroadcastsMovement()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        cat.UpdateMovement(new Position(1, 1), CatActionType.Stand, 2);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 5,
            Action: "Walk",
            StartPosition: new PositionDto(1, 1),
            TargetPosition: new PositionDto(10, 10),
            Speed: 2.5f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatTrajectoryChangedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.MovementVersion.Should().Be(5);
        cat.CurrentPosition.X.Should().Be(10);
        cat.CurrentPosition.Y.Should().Be(10);
        cat.CurrentAction.Should().Be(CatActionType.Walk);

        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _broadcasterMock.Verify(b => b.BroadcastCatMovedAsync(
            It.Is<CatMovementDto>(m =>
                m.CatId == catId &&
                m.MovementVersion == 5 &&
                m.Action == "Walk" &&
                m.TargetPosition.X == 10 &&
                m.TargetPosition.Y == 10 &&
                m.Speed == 2.5f),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_WhenCatExistsAndOlderOrEqualVersion_IgnoresMovementWithoutBroadcasting()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        cat.UpdateMovement(new Position(5, 5), CatActionType.Walk, 5);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 5,
            Action: "Walk",
            StartPosition: new PositionDto(0, 0),
            TargetPosition: new PositionDto(50, 50),
            Speed: 1.5f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatTrajectoryChangedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.MovementVersion.Should().Be(5);
        cat.CurrentPosition.X.Should().Be(5);
        cat.CurrentPosition.Y.Should().Be(5);

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatMovedAsync(It.IsAny<CatMovementDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenCatDoesNotExist_HandlesGracefullyWithoutBroadcasting()
    {
        var catId = Guid.NewGuid();
        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cat?)null);

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 10,
            Action: "Walk",
            StartPosition: new PositionDto(0, 0),
            TargetPosition: new PositionDto(10, 10),
            Speed: 1.0f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatTrajectoryChangedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatMovedAsync(It.IsAny<CatMovementDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Cat CreateTestCat(Guid catId)
    {
        return new Cat(
            id: catId,
            ownerId: Guid.NewGuid(),
            name: "Barsik",
            gender: Gender.Male,
            color: CoatColor.Orange,
            breed: CatBreed.MaineCoon,
            character: CatCharacter.Default(),
            coefficients: CatCoefficients.Default(),
            birthday: DateTimeOffset.UtcNow.AddYears(-2),
            initialState: CatStateSnapshot.Initial(),
            initialPosition: new Position(0, 0));
    }
}
