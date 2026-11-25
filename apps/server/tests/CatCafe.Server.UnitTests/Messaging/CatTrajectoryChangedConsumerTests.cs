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
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatTrajectoryChangedConsumerTests
{
    private readonly Mock<ICatRepository> _catRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly CatTrajectoryChangedConsumer _consumer;

    public CatTrajectoryChangedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _consumer = new CatTrajectoryChangedConsumer(
            _catRepositoryMock.Object,
            _unitOfWorkMock.Object,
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
        cat.CurrentPosition.X.Should().Be(1);
        cat.CurrentPosition.Y.Should().Be(1);
        cat.Movement.StartPosition.X.Should().Be(1);
        cat.Movement.StartPosition.Y.Should().Be(1);
        cat.Movement.TargetPosition.X.Should().Be(10);
        cat.Movement.TargetPosition.Y.Should().Be(10);
        cat.Movement.Speed.Should().Be(2.5f);
        cat.Movement.StartedAt.Should().Be(eventMessage.StartedAt);
        cat.CurrentAction.Should().Be(CatActionType.Walk);

        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatMovedAsync(It.IsAny<CatMovementDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenCatNotFound_LogsWarningAndDoesNotBroadcast()
    {
        var catId = Guid.NewGuid();

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cat?)null);

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 2,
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
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatMovedAsync(It.IsAny<CatMovementDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenUnknownActionType_DefaultsToWalkAction()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        cat.UpdateMovement(new Position(1, 1), CatActionType.Stand, 1);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            MovementVersion: 2,
            Action: "UnknownActionName",
            StartPosition: new PositionDto(1, 1),
            TargetPosition: new PositionDto(5, 5),
            Speed: 2.0f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatTrajectoryChangedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.CurrentAction.Should().Be(CatActionType.Walk);
        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Cat CreateTestCat(Guid catId)
    {
        return new Cat(
            catId,
            Guid.NewGuid(),
            "TestCat",
            Gender.Male,
            CoatColor.Black,
            CatBreed.BritishShorthair,
            CatCharacter.Friendly,
            CatCoefficients.Default(),
            DateTimeOffset.UtcNow,
            new CatStateSnapshot(100, 50, 50, default),
            new Position(0, 0));
    }
}
