using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatStateUpdatedConsumerTests
{
    private readonly Mock<ICatRepository> _catRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly CatStateUpdatedConsumer _consumer;

    public CatStateUpdatedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _consumer = new CatStateUpdatedConsumer(
            _catRepositoryMock.Object,
            _unitOfWorkMock.Object,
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
        cat.State.Hunger.Should().Be(30);
        cat.State.Happiness.Should().Be(90);
        cat.State.DeathTime.Should().Be(deathTime);

        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
    public async Task Consume_WhenCatNotFound_LogsWarningAndDoesNotBroadcast()
    {
        var catId = Guid.NewGuid();

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cat?)null);

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 85,
            Hunger: 30,
            Happiness: 90,
            Energy: 75,
            DeathTime: DateTimeOffset.UtcNow.AddDays(5),
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatStateUpdatedAsync(It.IsAny<Guid>(), It.IsAny<CatStateDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenDeathTimeIsNull_DefaultsDeathTimeToDefault()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 100,
            Hunger: 10,
            Happiness: 100,
            Energy: 100,
            DeathTime: null,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.State.DeathTime.Should().Be(default(DateTimeOffset));
        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_WhenDbUpdateConcurrencyExceptionOccurs_HandlesGracefullyWithoutThrowing()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException("Concurrency conflict"));

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 85,
            Hunger: 30,
            Happiness: 90,
            Energy: 75,
            DeathTime: null,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        var act = async () => await _consumer.Consume(consumeContextMock.Object);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Consume_WhenStaleTimestampReceived_IgnoresUpdateAndDoesNotBroadcast()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        var newerTime = DateTimeOffset.UtcNow;
        cat.UpdateState(new CatStateSnapshot(90, 20, 80, default), newerTime);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var staleEvent = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 40,
            Hunger: 70,
            Happiness: 10,
            Energy: 50,
            DeathTime: null,
            OccurredOn: newerTime.AddSeconds(-5));

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(staleEvent);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.State.Health.Should().Be(90);
        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatStateUpdatedAsync(It.IsAny<Guid>(), It.IsAny<CatStateDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenCatAlreadyDead_IgnoresUpdateAndDoesNotBroadcast()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        cat.MarkDead(DateTimeOffset.UtcNow.AddMinutes(-1));

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var eventMessage = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            Health: 80,
            Hunger: 10,
            Happiness: 90,
            Energy: 100,
            DeathTime: null,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatStateUpdatedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.State.Health.Should().Be(0);
        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatStateUpdatedAsync(It.IsAny<Guid>(), It.IsAny<CatStateDto>(), It.IsAny<CancellationToken>()), Times.Never);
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
