using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CatCafe.Server.UnitTests.Messaging;

public class CatActionChangedConsumerTests
{
    private readonly Mock<ICatEventsBroadcaster> _broadcasterMock;
    private readonly CatActionChangedConsumer _consumer;

    public CatActionChangedConsumerTests()
    {
        _broadcasterMock = new Mock<ICatEventsBroadcaster>();
        _consumer = new CatActionChangedConsumer(
            _broadcasterMock.Object,
            NullLogger<CatActionChangedConsumer>.Instance);
    }

    [Fact]
    public async Task Consume_ValidActionChangedEvent_BroadcastsActionStarted()
    {
        var actionId = Guid.NewGuid();
        var actorCatId = Guid.NewGuid();
        var targetCatId = Guid.NewGuid();

        var eventMessage = new CatActionChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            ActionId: actionId,
            EncounterId: "enc-42",
            ActorCatId: actorCatId,
            TargetCatId: targetCatId,
            Action: "Fight",
            MovementVersion: 15,
            OccurredOn: DateTimeOffset.UtcNow);

        var consumeContextMock = new Mock<ConsumeContext<CatActionChangedIntegrationEvent>>();
        consumeContextMock.SetupGet(c => c.Message).Returns(eventMessage);
        consumeContextMock.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);

        await _consumer.Consume(consumeContextMock.Object);

        _broadcasterMock.Verify(b => b.BroadcastCatActionStartedAsync(
            It.Is<CatActionDto>(a =>
                a.ActionId == actionId &&
                a.EncounterId == "enc-42" &&
                a.ActorCatId == actorCatId &&
                a.TargetCatId == targetCatId &&
                a.Action == "Fight" &&
                a.MovementVersion == 15),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
