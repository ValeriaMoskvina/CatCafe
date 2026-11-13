using CatCafe.CatsBrain.Application.Configuration;
using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Entities;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Application.Services;

public class SimulationEngine : ISimulationEngine
{
    private readonly ICatEventsPublisher _eventsPublisher;
    private readonly ILogger<SimulationEngine> _logger;
    private readonly Room _room;
    private readonly IOptionsMonitor<FeatureFlagsOptions>? _featureFlagsMonitor;
    private readonly IOptions<FeatureFlagsOptions>? _featureFlags;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public SimulationEngine(
        ICatEventsPublisher eventsPublisher,
        ILogger<SimulationEngine> logger,
        Room? room = null,
        IOptionsMonitor<FeatureFlagsOptions>? featureFlagsMonitor = null,
        IOptions<FeatureFlagsOptions>? featureFlags = null)
    {
        _eventsPublisher = eventsPublisher;
        _logger = logger;
        _room = room ?? Room.Create(Guid.NewGuid(), new RoomBounds(0, 100, 0, 100));
        _featureFlagsMonitor = featureFlagsMonitor;
        _featureFlags = featureFlags;
    }

    private FeatureFlagsOptions CurrentFeatureFlags =>
        _featureFlagsMonitor?.CurrentValue ?? _featureFlags?.Value ?? new FeatureFlagsOptions();

    public async Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var cat = CatAgent.Create(
                @event.CatId,
                @event.Character,
                @event.Coefficients,
                @event.InitialPosition,
                @event.CreatedAt
            );

            _room.AddCat(cat);

            var movementUpdate = new CatMovementUpdateIntegrationEvent(
                cat.Id,
                cat.MovementVersion,
                cat.CurrentAction,
                cat.Movement.StartPosition,
                cat.Movement.TargetPosition,
                cat.Movement.Speed,
                cat.Movement.StartedAt
            );

            await _eventsPublisher.PublishMovementAsync(movementUpdate, cancellationToken);
            _logger.LogInformation("Cat {CatId} registered in simulation room at position ({X}, {Y})", cat.Id, cat.Movement.StartPosition.X, cat.Movement.StartPosition.Y);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task HandleUserFeedAsync(UserFeedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            _room.FeedCat(@event.CatId, @event.Timestamp, TimeSpan.FromSeconds(5));
            await FlushEventsAsync(cancellationToken);
            _logger.LogInformation("User {UserId} fed cat {CatId}", @event.UserId, @event.CatId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task HandleUserPetAsync(UserPetIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            _room.PetCat(@event.CatId, @event.Timestamp, TimeSpan.FromSeconds(3));
            await FlushEventsAsync(cancellationToken);
            _logger.LogInformation("User {UserId} petted cat {CatId}", @event.UserId, @event.CatId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task HandleCatDiedAsync(Guid catId, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            _room.RemoveCat(catId);
            await FlushEventsAsync(cancellationToken);
            _logger.LogInformation("Cat {CatId} removed from simulation room due to death", catId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task TickAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var flags = CurrentFeatureFlags;
            var damageSettings = flags.RandomFightDamage
                ? CombatDamageSettings.CreateRandom(5.0, 30.0)
                : CombatDamageSettings.CreateFixed(20.0);

            _room.Tick(now);
            _room.CheckEncounters(now, damageSettings);
            await FlushEventsAsync(cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task FlushEventsAsync(CancellationToken cancellationToken)
    {
        var domainEvents = _room.CollectAndClearDomainEvents();

        foreach (var domainEvent in domainEvents)
        {
            switch (domainEvent)
            {
                case CatMovementUpdatedDomainEvent movementEvt:
                    var currentAction = _room.TryGetCat(movementEvt.CatId, out var cat) && cat != null ? cat.CurrentAction : CatActionType.Stand;
                    await _eventsPublisher.PublishMovementAsync(new CatMovementUpdateIntegrationEvent(
                        movementEvt.CatId,
                        movementEvt.Movement.MovementVersion,
                        currentAction,
                        movementEvt.Movement.StartPosition,
                        movementEvt.Movement.TargetPosition,
                        movementEvt.Movement.Speed,
                        movementEvt.Movement.StartedAt
                    ), cancellationToken);
                    break;

                case CatActionStartedDomainEvent actionStarted:
                    await _eventsPublisher.PublishActionStartedAsync(new CatActionStartedIntegrationEvent(
                        actionStarted.CatId,
                        actionStarted.Action,
                        actionStarted.TargetCatId,
                        actionStarted.DurationSeconds,
                        actionStarted.StartedAt,
                        actionStarted.ActionId
                    ), cancellationToken);
                    break;

                case CatActionEndedDomainEvent actionEnded:
                    await _eventsPublisher.PublishActionEndedAsync(new CatActionEndedIntegrationEvent(
                        actionEnded.CatId,
                        actionEnded.Action,
                        actionEnded.EndedAt
                    ), cancellationToken);
                    break;

                case CatVitalsEffectDomainEvent vitalsEffect:
                    await _eventsPublisher.PublishVitalsEffectAsync(new CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent(
                        vitalsEffect.CatId,
                        vitalsEffect.Reason,
                        vitalsEffect.DeltaHealth,
                        vitalsEffect.DeltaHunger,
                        vitalsEffect.DeltaHappiness,
                        vitalsEffect.Timestamp,
                        vitalsEffect.ActionId
                    ), cancellationToken);
                    break;
            }
        }
    }
}
