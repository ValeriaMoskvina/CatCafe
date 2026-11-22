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

public class SimulationEngine : ISimulationEngine, IDisposable
{
    private readonly ICatEventsPublisher _eventsPublisher;
    private readonly ILogger<SimulationEngine> _logger;
    private readonly Room _room;
    private readonly IDisposable? _optionsChangeToken;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private CombatDamageSettings _cachedCombatSettings;
    private double _cachedSpeedMultiplier;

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

        var initialFlags = featureFlagsMonitor?.CurrentValue ?? featureFlags?.Value ?? new FeatureFlagsOptions();
        UpdateCachedSettings(initialFlags);

        if (featureFlagsMonitor != null)
        {
            _optionsChangeToken = featureFlagsMonitor.OnChange(updatedFlags =>
            {
                UpdateCachedSettings(updatedFlags);
                _logger.LogInformation(
                    "Feature flags updated: RandomFightDamage={RandomFightDamage}, FastCatSpeed={FastCatSpeed}, Multiplier={Multiplier}",
                    updatedFlags.RandomFightDamage,
                    updatedFlags.FastCatSpeed,
                    updatedFlags.FastCatSpeedMultiplier);
            });
        }
    }

    private void UpdateCachedSettings(FeatureFlagsOptions flags)
    {
        _cachedCombatSettings = flags.RandomFightDamage
            ? CombatDamageSettings.CreateRandom(5.0, 30.0)
            : CombatDamageSettings.CreateFixed(20.0);

        _cachedSpeedMultiplier = flags.FastCatSpeed
            ? (flags.FastCatSpeedMultiplier > 0.0 ? flags.FastCatSpeedMultiplier : 2.0)
            : 1.0;
    }

    public void Dispose()
    {
        _optionsChangeToken?.Dispose();
        _lock.Dispose();
    }

    public async Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_room.TryGetCat(@event.CatId, out _))
            {
                _logger.LogInformation("Cat {CatId} already present in simulation room, skipping duplicate registration", @event.CatId);
                return;
            }

            var baseVersion = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var cat = CatAgent.Create(
                @event.CatId,
                @event.Character,
                @event.Coefficients,
                @event.InitialPosition,
                @event.CreatedAt,
                baseVersion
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
            _room.Tick(now, _cachedSpeedMultiplier);
            _room.CheckEncounters(now, _cachedCombatSettings);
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

        foreach (var vitalsEffect in domainEvents.OfType<CatVitalsEffectDomainEvent>())
        {
            await _eventsPublisher.PublishVitalsEffectAsync(new CatCafe.CatsBrain.Application.Contracts.CatVitalsEffectIntegrationEvent(
                vitalsEffect.CatId,
                vitalsEffect.Reason,
                vitalsEffect.DeltaHealth,
                vitalsEffect.DeltaHunger,
                vitalsEffect.DeltaHappiness,
                vitalsEffect.Timestamp,
                vitalsEffect.ActionId
            ), cancellationToken);
        }
        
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

                case CatVitalsEffectDomainEvent:
                    break;
            }
        }
    }
}
