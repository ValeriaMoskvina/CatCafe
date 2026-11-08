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
        // Arrange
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

        // Act
        await _publisher.PublishAsync(nameof(CatCreatedDomainEvent), content);

        // Assert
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
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenCatFedDomainEvent_PublishesCatFedIntegrationEvent()
    {
        // Arrange
        var catId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainEvent = new CatFedDomainEvent(catId, userId, DateTimeOffset.UtcNow);
        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);

        // Act
        await _publisher.PublishAsync(nameof(CatFedDomainEvent), content);

        // Assert
        _publishEndpointMock.Verify(x => x.Publish(
            It.Is<CatFedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenCatPettedDomainEvent_PublishesCatPettedIntegrationEvent()
    {
        // Arrange
        var catId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainEvent = new CatPettedDomainEvent(catId, userId, DateTimeOffset.UtcNow);
        var content = JsonSerializer.Serialize(domainEvent, SerializerOptions);

        // Act
        await _publisher.PublishAsync(nameof(CatPettedDomainEvent), content);

        // Assert
        _publishEndpointMock.Verify(x => x.Publish(
            It.Is<CatPettedIntegrationEvent>(e =>
                e.CatId == catId &&
                e.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenUnknownEvent_DoesNotPublish()
    {
        // Act
        await _publisher.PublishAsync("SomeOtherUnknownEvent", "{}");

        // Assert
        _publishEndpointMock.Verify(x => x.Publish(It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
