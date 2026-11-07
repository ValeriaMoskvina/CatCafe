using System.Text.Json;
using System.Text.Json.Serialization;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Domain.Cats.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging;

public class RabbitMqPublisher : IRabbitMqPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<RabbitMqPublisher> _logger;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public RabbitMqPublisher(IPublishEndpoint publishEndpoint, ILogger<RabbitMqPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync(string eventType, string content, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing outbox event of type {EventType} for publishing to RabbitMQ.", eventType);

        switch (eventType)
        {
            case nameof(CatCreatedDomainEvent):
            {
                var domainEvent = JsonSerializer.Deserialize<CatCreatedDomainEvent>(content, SerializerOptions);
                if (domainEvent is null)
                {
                    _logger.LogWarning("Failed to deserialize {EventType} content: {Content}", eventType, content);
                    return;
                }

                var integrationEvent = new CatCreatedIntegrationEvent(
                    EventId: Guid.NewGuid(),
                    CatId: domainEvent.CatId,
                    OwnerId: domainEvent.OwnerId,
                    Name: domainEvent.Name,
                    Breed: domainEvent.Breed.ToString(),
                    CoatColor: domainEvent.Color.ToString(),
                    Gender: domainEvent.Gender.ToString(),
                    Character: domainEvent.Character.Type.ToString(),
                    Coefficients: new CatCoefficientsDto(
                        domainEvent.Coefficients.Tactility,
                        domainEvent.Coefficients.Happiness,
                        domainEvent.Coefficients.Satiety),
                    InitialPosition: new PositionDto(
                        domainEvent.InitialPosition.X,
                        domainEvent.InitialPosition.Y),
                    OccurredOn: domainEvent.OccurredOn);

                await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                _logger.LogInformation("Published CatCreatedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                break;
            }

            case nameof(CatFedDomainEvent):
            {
                var domainEvent = JsonSerializer.Deserialize<CatFedDomainEvent>(content, SerializerOptions);
                if (domainEvent is null)
                {
                    _logger.LogWarning("Failed to deserialize {EventType} content: {Content}", eventType, content);
                    return;
                }

                var integrationEvent = new CatFedIntegrationEvent(
                    EventId: Guid.NewGuid(),
                    CatId: domainEvent.CatId,
                    UserId: domainEvent.UserId,
                    OccurredOn: domainEvent.OccurredOn);

                await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                _logger.LogInformation("Published CatFedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                break;
            }

            case nameof(CatPettedDomainEvent):
            {
                var domainEvent = JsonSerializer.Deserialize<CatPettedDomainEvent>(content, SerializerOptions);
                if (domainEvent is null)
                {
                    _logger.LogWarning("Failed to deserialize {EventType} content: {Content}", eventType, content);
                    return;
                }

                var integrationEvent = new CatPettedIntegrationEvent(
                    EventId: Guid.NewGuid(),
                    CatId: domainEvent.CatId,
                    UserId: domainEvent.UserId,
                    OccurredOn: domainEvent.OccurredOn);

                await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                _logger.LogInformation("Published CatPettedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                break;
            }

            default:
                _logger.LogDebug("Outbox event type {EventType} does not map to an integration event. Skipping.", eventType);
                break;
        }
    }
}
