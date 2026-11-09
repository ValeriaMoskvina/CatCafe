using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Cats.ValueObjects;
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
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly CatDiedConsumer _consumer;

    public CatDiedConsumerTests()
    {
        _catRepositoryMock = new Mock<ICatRepository>();
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _consumer = new CatDiedConsumer(
            _catRepositoryMock.Object,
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
        _broadcasterMock.Verify(b => b.BroadcastCatDiedAsync(catId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_WhenCatDoesNotExist_HandlesGracefullyWithoutBroadcasting()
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
        _broadcasterMock.Verify(b => b.BroadcastCatDiedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Cat CreateTestCat(Guid catId)
    {
        return new Cat(
            id: catId,
            ownerId: Guid.NewGuid(),
            name: "Snowball",
            gender: Gender.Female,
            color: CoatColor.White,
            breed: CatBreed.MaineCoon,
            character: CatCharacter.Default(),
            coefficients: CatCoefficients.Default(),
            birthday: DateTimeOffset.UtcNow.AddYears(-3),
            initialState: CatStateSnapshot.Initial(),
            initialPosition: new Position(0, 0));
    }
}
