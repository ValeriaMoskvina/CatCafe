using System.Text.Json;
using CatCafe.Contracts;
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

    public RabbitMqPublisher(IPublishEndpoint publishEndpoint, ILogger<RabbitMqPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync(string eventType, string content, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (eventType)
            {
                case nameof(CatCreatedDomainEvent):
                {
                    var domainEvent = JsonSerializer.Deserialize<CatCreatedDomainEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (domainEvent != null)
                    {
                        var integrationEvent = new CatCreatedIntegrationEvent(
                            Guid.NewGuid(),
                            domainEvent.CatId,
                            domainEvent.OwnerId,
                            domainEvent.Name,
                            domainEvent.Breed.ToString(),
                            domainEvent.Color.ToString(),
                            domainEvent.Gender.ToString(),
                            domainEvent.Character?.Type.ToString() ?? "Normal",
                            new CatCoefficientsDto(
                                domainEvent.Coefficients?.Tactility ?? 1.0f,
                                domainEvent.Coefficients?.Happiness ?? 1.0f,
                                domainEvent.Coefficients?.Satiety ?? 1.0f),
                            new PositionDto(
                                domainEvent.InitialPosition.X,
                                domainEvent.InitialPosition.Y),
                            domainEvent.OccurredOn);

                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                case nameof(CatCreatedIntegrationEvent):
                {
                    var integrationEvent = JsonSerializer.Deserialize<CatCreatedIntegrationEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (integrationEvent != null)
                    {
                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                case nameof(CatFedDomainEvent):
                {
                    var domainEvent = JsonSerializer.Deserialize<CatFedDomainEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (domainEvent != null)
                    {
                        var integrationEvent = new CatFedIntegrationEvent(
                            Guid.NewGuid(),
                            domainEvent.CatId,
                            domainEvent.UserId,
                            domainEvent.OccurredOn);

                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                case nameof(CatFedIntegrationEvent):
                {
                    var integrationEvent = JsonSerializer.Deserialize<CatFedIntegrationEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (integrationEvent != null)
                    {
                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                case nameof(CatPettedDomainEvent):
                {
                    var domainEvent = JsonSerializer.Deserialize<CatPettedDomainEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (domainEvent != null)
                    {
                        var integrationEvent = new CatPettedIntegrationEvent(
                            Guid.NewGuid(),
                            domainEvent.CatId,
                            domainEvent.UserId,
                            domainEvent.OccurredOn);

                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                case nameof(CatPettedIntegrationEvent):
                {
                    var integrationEvent = JsonSerializer.Deserialize<CatPettedIntegrationEvent>(content, ContractsJsonSerializerOptions.Default);
                    if (integrationEvent != null)
                    {
                        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
                    }
                    break;
                }

                default:
                    _logger.LogWarning("Unhandled outbox event type: {EventType}", eventType);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish outbox event {EventType}", eventType);
            throw;
        }
    }
}
