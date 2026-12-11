using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Domain.Cats.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Messaging;

public class RabbitMqPublisher(IPublishEndpoint publishEndpoint, ILogger<RabbitMqPublisher> logger) : IRabbitMqPublisher
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task PublishAsync(
        string eventType,
        string content,
        string? traceParent = null,
        string? traceState = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            switch (eventType)
            {
                case nameof(CatCreatedDomainEvent):
                    {
                        var domainEvent = JsonSerializer.Deserialize<CatCreatedDomainEvent>(content, SerializerOptions);
                        if (domainEvent != null)
                        {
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

                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatCreatedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                        }
                        break;
                    }

                case nameof(CatCreatedIntegrationEvent):
                    {
                        var integrationEvent = JsonSerializer.Deserialize<CatCreatedIntegrationEvent>(content, SerializerOptions);
                        if (integrationEvent != null)
                        {
                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatCreatedIntegrationEvent for cat {CatId} to RabbitMQ.", integrationEvent.CatId);
                        }
                        break;
                    }

                case nameof(CatFedDomainEvent):
                    {
                        var domainEvent = JsonSerializer.Deserialize<CatFedDomainEvent>(content, SerializerOptions);
                        if (domainEvent != null)
                        {
                            var integrationEvent = new CatFedIntegrationEvent(
                                EventId: Guid.NewGuid(),
                                CatId: domainEvent.CatId,
                                UserId: domainEvent.UserId,
                                OccurredOn: domainEvent.OccurredOn);

                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatFedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                        }
                        break;
                    }

                case nameof(CatFedIntegrationEvent):
                    {
                        var integrationEvent = JsonSerializer.Deserialize<CatFedIntegrationEvent>(content, SerializerOptions);
                        if (integrationEvent != null)
                        {
                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatFedIntegrationEvent for cat {CatId} to RabbitMQ.", integrationEvent.CatId);
                        }
                        break;
                    }

                case nameof(CatPettedDomainEvent):
                    {
                        var domainEvent = JsonSerializer.Deserialize<CatPettedDomainEvent>(content, SerializerOptions);
                        if (domainEvent != null)
                        {
                            var integrationEvent = new CatPettedIntegrationEvent(
                                EventId: Guid.NewGuid(),
                                CatId: domainEvent.CatId,
                                UserId: domainEvent.UserId,
                                OccurredOn: domainEvent.OccurredOn);

                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatPettedIntegrationEvent for cat {CatId} to RabbitMQ.", domainEvent.CatId);
                        }
                        break;
                    }

                case nameof(CatPettedIntegrationEvent):
                    {
                        var integrationEvent = JsonSerializer.Deserialize<CatPettedIntegrationEvent>(content, SerializerOptions);
                        if (integrationEvent != null)
                        {
                            await PublishWithHeadersAsync(integrationEvent, traceParent, traceState, correlationId, cancellationToken);
                            logger.LogInformation("Published CatPettedIntegrationEvent for cat {CatId} to RabbitMQ.", integrationEvent.CatId);
                        }
                        break;
                    }

                default:
                    logger.LogDebug("Outbox event type {EventType} does not map to an integration event. Skipping.", eventType);
                    break;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to publish outbox event {EventType}", eventType);
            throw;
        }
    }

    private Task PublishWithHeadersAsync<T>(
        T integrationEvent,
        string? traceParent,
        string? traceState,
        string? correlationId,
        CancellationToken cancellationToken) where T : class
    {
        return publishEndpoint.Publish(integrationEvent, (PublishContext<T> ctx) =>
        {
            if (Activity.Current == null)
            {
                if (!string.IsNullOrWhiteSpace(traceParent))
                {
                    ctx.Headers.Set("traceparent", traceParent);
                }
                if (!string.IsNullOrWhiteSpace(traceState))
                {
                    ctx.Headers.Set("tracestate", traceState);
                }
            }
            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                ctx.Headers.Set("x-correlation-id", correlationId);
            }
        }, cancellationToken);
    }
}
