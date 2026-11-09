using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatDiedConsumerTests
{
    private readonly Mock<ICatRepository> _catRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly CatDiedConsumer _consumer;

    public CatDiedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _consumer = new CatDiedConsumer(
            _catRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _broadcasterMock.Object,
            NullLogger<CatDiedConsumer>.Instance,
            _userRepositoryMock.Object);
    }

    [Fact]
    public async Task Consume_WhenCatExists_MarksCatAsDeadAndBroadcastsDiedEvent()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        var deathTime = DateTimeOffset.UtcNow;
        var owner = new User(cat.OwnerId, "Owner", "owner@example.com");
        owner.AddCat(catId);

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        _userRepositoryMock
            .Setup(r => r.GetByIdAsync(cat.OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);

        var eventMessage = new CatDiedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            DeathTime: deathTime,
            DeathReason: "Starvation",
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatDiedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        cat.IsAlive.Should().BeFalse();
        cat.State.Health.Should().Be(0);
        cat.State.DeathTime.Should().Be(deathTime);

        owner.CatIds.Should().NotContain(catId);

        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _userRepositoryMock.Verify(r => r.UpdateAsync(owner, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _broadcasterMock.Verify(b => b.BroadcastCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_WhenCatNotFound_LogsWarningAndDoesNotBroadcast()
    {
        var catId = Guid.NewGuid();

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cat?)null);

        var eventMessage = new CatDiedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            DeathTime: DateTimeOffset.UtcNow,
            DeathReason: "Starvation",
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatDiedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        _catRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Cat>(), It.IsAny<CancellationToken>()), Times.Never);
        _userRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _broadcasterMock.Verify(b => b.BroadcastCatDiedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Consume_WhenUserRepositoryIsNull_DoesNotThrowAndBroadcasts()
    {
        var catId = Guid.NewGuid();
        var cat = CreateTestCat(catId);
        var deathTime = DateTimeOffset.UtcNow;

        _catRepositoryMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cat);

        var consumerWithoutUserRepo = new CatDiedConsumer(
            _catRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _broadcasterMock.Object,
            NullLogger<CatDiedConsumer>.Instance,
            userRepository: null);

        var eventMessage = new CatDiedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: catId,
            DeathTime: deathTime,
            DeathReason: "Starvation",
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatDiedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await consumerWithoutUserRepo.Consume(consumeContextMock.Object);

        cat.IsAlive.Should().BeFalse();
        _catRepositoryMock.Verify(r => r.UpdateAsync(cat, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _broadcasterMock.Verify(b => b.BroadcastCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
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
