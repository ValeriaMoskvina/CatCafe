using System.Text.Json;
using System.Text.Json.Serialization;
using CatCafe.Contracts.Events;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Events;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Messaging;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class RabbitMqPublisherTests
{
    private readonly Mock<IPublishEndpoint> _publishEndpointMock = new();
    private readonly RabbitMqPublisher _publisher;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public RabbitMqPublisherTests()
    {
        _publisher = new RabbitMqPublisher(_publishEndpointMock.Object, NullLogger<RabbitMqPublisher>.Instance);
    }

    [Fact]
    public async Task PublishAsync_WhenCatCreatedDomainEvent_PublishesCatCreatedIntegrationEvent()
    {
        var catId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var domainEvent = new CatCreatedDomainEvent(
            CatId: catId,
            OwnerId: ownerId,
            Name: "Мурзик",
            Gender: Gender.Male,
            Breed: CatBreed.BritishShorthair,
            Color: CoatColor.Orange,
            Character: CatCharacter.Friendly,
            Coefficients: new CatCoefficients(1.5f, 1.2f, 0.9f),
            InitialPosition: new Position(12.5f, 25.0f),
            OccurredOn: DateTimeOffset.UtcNow);

        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);

        await _publisher.PublishAsync(nameof(CatCreatedDomainEvent), content);

        _publishEndpointMock.Verify(x => x.Publish(
            It.Is<CatCreatedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.OwnerId == ownerId &&
                e.Name == "Мурзик" &&
                e.Breed == CatBreed.BritishShorthair.ToString() &&
                e.CoatColor == CoatColor.Orange.ToString() &&
                e.Gender == Gender.Male.ToString() &&
                e.Character == CharacterType.Friendly.ToString() &&
                e.Coefficients.Tactility == 1.5f &&
                e.InitialPosition.X == 12.5f &&
                e.InitialPosition.Y == 25.0f),
            It.IsAny<IPipe<PublishContext<CatCreatedIntegrationEvent>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenCatFedDomainEvent_PublishesCatFedIntegrationEvent()
    {
        var catId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainEvent = new CatFedDomainEvent(catId, userId, DateTimeOffset.UtcNow);
        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);

        await _publisher.PublishAsync(nameof(CatFedDomainEvent), content);

        _publishEndpointMock.Verify(x => x.Publish(
            It.Is<CatFedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.UserId == userId),
            It.IsAny<IPipe<PublishContext<CatFedIntegrationEvent>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenCatPettedDomainEvent_PublishesCatPettedIntegrationEvent()
    {
        var catId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainEvent = new CatPettedDomainEvent(catId, userId, DateTimeOffset.UtcNow);
        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);

        await _publisher.PublishAsync(nameof(CatPettedDomainEvent), content);

        _publishEndpointMock.Verify(x => x.Publish(
            It.Is<CatPettedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.UserId == userId),
            It.IsAny<IPipe<PublishContext<CatPettedIntegrationEvent>>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WithTraceContext_SetsHeadersOnPublishContext()
    {
        var domainEvent = new CatFedDomainEvent(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);
        var traceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        var traceState = "congo=t61rcWkgMzE";
        var correlationId = Guid.NewGuid().ToString();

        IPipe<PublishContext<CatFedIntegrationEvent>>? capturedPipe = null;
        _publishEndpointMock
            .Setup(x => x.Publish(
                It.IsAny<CatFedIntegrationEvent>(),
                It.IsAny<IPipe<PublishContext<CatFedIntegrationEvent>>>(),
                It.IsAny<CancellationToken>()))
            .Callback<CatFedIntegrationEvent, IPipe<PublishContext<CatFedIntegrationEvent>>, CancellationToken>((_, pipe, _) => capturedPipe = pipe)
            .Returns(Task.CompletedTask);

        await _publisher.PublishAsync(nameof(CatFedDomainEvent), content, traceParent, traceState, correlationId);

        capturedPipe.Should().NotBeNull();
        var publishContextMock = new Mock<PublishContext<CatFedIntegrationEvent>>();
        var headersMock = new Mock<SendHeaders>();
        publishContextMock.SetupGet(c => c.Headers).Returns(headersMock.Object);

        await capturedPipe!.Send(publishContextMock.Object);

        headersMock.Verify(h => h.Set("traceparent", traceParent), Times.Once);
        headersMock.Verify(h => h.Set("tracestate", traceState), Times.Once);
        headersMock.Verify(h => h.Set("x-correlation-id", correlationId), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenUnknownEvent_DoesNotPublish()
    {
        await _publisher.PublishAsync("SomeOtherUnknownEvent", "{}");

        _publishEndpointMock.Verify(x => x.Publish(It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Never);
        _publishEndpointMock.Verify(x => x.Publish(It.IsAny<object>(), It.IsAny<IPipe<PublishContext<object>>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
