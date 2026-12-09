using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using CatCafe.CatsWorker.Application.Configuration;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.Contracts.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsWorker.Application.Services;

public class VitalsEngine : IVitalsEngine
{
    private readonly ICatVitalsPublisher _vitalsPublisher;
    private readonly ILogger<VitalsEngine> _logger;
    private readonly VitalsEngineOptions _options;
    private readonly ConcurrentDictionary<Guid, CatVitals> _cats = new();
    private readonly ConcurrentDictionary<Guid, object> _catLocks = new();
    private readonly ConcurrentDictionary<Guid, byte> _processedActionIds = new();
    private readonly ConcurrentQueue<Guid> _processedActionIdQueue = new();
    private const int MaxProcessedActionIds = 2000;

    private object GetCatLock(Guid catId) => _catLocks.GetOrAdd(catId, static _ => new object());

    public int TrackedCatsCount => _cats.Count;

    public IReadOnlyCollection<CatVitals> TrackedCats => Cats;

    public IReadOnlyCollection<CatVitals> Cats => _cats.Values.ToList().AsReadOnly();

    public VitalsEngine(
        ICatVitalsPublisher vitalsPublisher,
        ILogger<VitalsEngine> logger,
        IOptions<VitalsEngineOptions>? options = null)
    {
        _vitalsPublisher = vitalsPublisher;
        _logger = logger;
        _options = options?.Value ?? new VitalsEngineOptions();

        _logger.LogInformation(
            "VitalsEngine инициализирован: Голод={HungerRate:F1}%/мин, Тоска={HappinessDecay:F1}%/мин, Урон={HealthDamage:F1}%/мин",
            _options.HungerIncreasePerMinute,
            _options.HappinessDecreasePerMinute,
            _options.HealthDamagePerMinute);
    }

    public bool TryAddCat(CatVitals vitals)
    {
        ArgumentNullException.ThrowIfNull(vitals);

        var added = _cats.TryAdd(vitals.Id, vitals);
        if (added)
        {
            _logger.LogInformation("Кот {CatId} добавлен в реестр отслеживания виталов", vitals.Id);
        }
        else
        {
            _logger.LogWarning("Кот {CatId} уже присутствует в реестре отслеживания виталов", vitals.Id);
        }

        return added;
    }

    public bool TryGetCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals)
    {
        return _cats.TryGetValue(catId, out vitals);
    }

    public bool TryRemoveCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals)
    {
        var removed = _cats.TryRemove(catId, out vitals);
        if (removed)
        {
            _catLocks.TryRemove(catId, out _);
            _logger.LogInformation("Кот {CatId} удален из реестра отслеживания виталов", catId);
        }

        return removed;
    }

    public async Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var coefficients = @event.Coefficients != null
            ? new CatCoefficients(@event.Coefficients.Tactility, @event.Coefficients.Happiness, @event.Coefficients.Satiety)
            : CatCoefficients.Default;

        var isRestored = @event.Health.HasValue && @event.Hunger.HasValue && @event.Happiness.HasValue;
        var vitals = isRestored
            ? CatVitals.Restore(@event.CatId, coefficients, @event.Health!.Value, @event.Hunger!.Value, @event.Happiness!.Value, @event.OccurredOn)
            : CatVitals.Create(@event.CatId, coefficients, @event.OccurredOn);

        if (!vitals.IsAlive || (@event.DeathTime.HasValue && @event.DeathTime.Value <= @event.OccurredOn))
        {
            _logger.LogInformation("Кот {CatId} ({CatName}) уже мёртв и не будет отслеживаться в VitalsEngine", @event.CatId, @event.Name);
            return;
        }

        var added = TryAddCat(vitals);
        if (!added)
        {
            _logger.LogWarning("Кот {CatId} уже отслеживается в VitalsEngine", @event.CatId);
            return;
        }

        _logger.LogInformation("Кот {CatId} ({CatName}) успешно зарегистрирован в VitalsEngine", @event.CatId, @event.Name);

        if (isRestored)
        {
            return;
        }

        var deathTime = vitals.CalculateDeathTime(
            @event.OccurredOn,
            _options.HungerIncreasePerMinute,
            _options.HappinessDecreasePerMinute,
            _options.HealthDamagePerMinute);

        var stateEvent = new CatStateUpdatedIntegrationEvent(
            Guid.NewGuid(),
            vitals.Id,
            (int)Math.Round(vitals.Health),
            (int)Math.Round(vitals.Hunger),
            (int)Math.Round(vitals.Happiness),
            100,
            deathTime,
            @event.OccurredOn
        );

        await _vitalsPublisher.PublishStateUpdatedAsync(stateEvent, cancellationToken);
    }

    public async Task HandleCatFedAsync(CatFedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (!_cats.TryGetValue(@event.CatId, out var vitals))
        {
            return;
        }

        if (@event.EventId != Guid.Empty && !TryRecordActionId(@event.EventId))
        {
            return;
        }

        IReadOnlyList<object> pendingEvents;
        lock (GetCatLock(vitals.Id))
        {
            if (!vitals.IsAlive)
            {
                return;
            }

            var hungerDelta = -30.0 * Math.Max(0.5, vitals.Coefficients.Satiety);
            var happinessDelta = 10.0 * Math.Max(0.5, vitals.Coefficients.Happiness);

            vitals.ApplyEffect(0.0, hungerDelta, happinessDelta, VitalsEffectReason.EatingFood.ToString(), @event.OccurredOn);
            pendingEvents = CollectIntegrationEventsLocked(vitals, @event.OccurredOn);
        }

        await PublishIntegrationEventsAsync(pendingEvents, cancellationToken);
    }

    public async Task HandleCatPettedAsync(CatPettedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (!_cats.TryGetValue(@event.CatId, out var vitals))
        {
            return;
        }

        if (@event.EventId != Guid.Empty && !TryRecordActionId(@event.EventId))
        {
            return;
        }

        IReadOnlyList<object> pendingEvents;
        lock (GetCatLock(vitals.Id))
        {
            if (!vitals.IsAlive)
            {
                return;
            }

            var happinessDelta = 15.0 * Math.Max(0.5, vitals.Coefficients.Tactility);
            vitals.ApplyEffect(0.0, 0.0, happinessDelta, VitalsEffectReason.PlayerPet.ToString(), @event.OccurredOn);
            pendingEvents = CollectIntegrationEventsLocked(vitals, @event.OccurredOn);
        }

        await PublishIntegrationEventsAsync(pendingEvents, cancellationToken);
    }

    public async Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (@event.ActionId != Guid.Empty && !TryRecordActionId(@event.ActionId))
        {
            return;
        }

        if (!_cats.TryGetValue(@event.CatId, out var vitals))
        {
            return;
        }

        IReadOnlyList<object> pendingEvents;
        lock (GetCatLock(vitals.Id))
        {
            if (!vitals.IsAlive)
            {
                return;
            }

            vitals.ApplyEffect(@event.DeltaHealth, @event.DeltaHunger, @event.DeltaHappiness, @event.Reason, @event.OccurredOn);
            pendingEvents = CollectIntegrationEventsLocked(vitals, @event.OccurredOn);
        }

        await PublishIntegrationEventsAsync(pendingEvents, cancellationToken);
    }

    public async Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var hungerRatePerSecond = _options.HungerIncreasePerMinute / 60.0;
        var happinessDecayRatePerSecond = _options.HappinessDecreasePerMinute / 60.0;
        var damageRatePerSecond = _options.HealthDamagePerMinute / 60.0;

        PruneDeadCats(TimeSpan.FromMinutes(1), now);

        foreach (var vitals in _cats.Values)
        {
            IReadOnlyList<object> pendingEvents;
            lock (GetCatLock(vitals.Id))
            {
                if (!vitals.IsAlive)
                {
                    continue;
                }

                vitals.Tick(
                    deltaTime,
                    now,
                    hungerRatePerSecond,
                    happinessDecayRatePerSecond,
                    damageRatePerSecond,
                    damageRatePerSecond);

                pendingEvents = CollectIntegrationEventsLocked(vitals, now);
            }

            await PublishIntegrationEventsAsync(pendingEvents, cancellationToken);
        }
    }

    public int PruneDeadCats(TimeSpan gracePeriod, DateTimeOffset now)
    {
        var pruned = 0;
        foreach (var (id, vitals) in _cats)
        {
            bool shouldRemove;
            lock (GetCatLock(id))
            {
                shouldRemove = !vitals.IsAlive && vitals.DiedAt.HasValue && now - vitals.DiedAt.Value >= gracePeriod;
            }

            if (shouldRemove && _cats.TryRemove(id, out _))
            {
                _catLocks.TryRemove(id, out _);
                pruned++;
                _logger.LogInformation("Умерший кот {CatId} удален из памяти после истечения grace-периода ({GracePeriod})", id, gracePeriod);
            }
        }

        return pruned;
    }

    private bool TryRecordActionId(Guid actionId)
    {
        if (actionId == Guid.Empty)
        {
            return true;
        }

        if (!_processedActionIds.TryAdd(actionId, 0))
        {
            return false;
        }

        _processedActionIdQueue.Enqueue(actionId);

        while (_processedActionIdQueue.Count > MaxProcessedActionIds && _processedActionIdQueue.TryDequeue(out var oldId))
        {
            _processedActionIds.TryRemove(oldId, out _);
        }

        return true;
    }

    private List<object> CollectIntegrationEventsLocked(CatVitals vitals, DateTimeOffset now)
    {
        var domainEvents = vitals.DomainEvents.ToList();
        vitals.ClearDomainEvents();

        if (domainEvents.Count == 0)
        {
            return [];
        }

        var result = new List<object>(domainEvents.Count);
        foreach (var domainEvent in domainEvents)
        {
            if (domainEvent is CatDiedDomainEvent died)
            {
                result.Add(new CatDiedIntegrationEvent(
                    Guid.NewGuid(),
                    died.CatId,
                    died.DiedAt,
                    died.Reason.ToString(),
                    now
                ));
            }
            else if (domainEvent is CatVitalsUpdatedDomainEvent updated)
            {
                var deathTime = vitals.CalculateDeathTime(
                    now,
                    _options.HungerIncreasePerMinute,
                    _options.HappinessDecreasePerMinute,
                    _options.HealthDamagePerMinute);

                result.Add(new CatStateUpdatedIntegrationEvent(
                    Guid.NewGuid(),
                    updated.CatId,
                    (int)Math.Round(updated.Health),
                    (int)Math.Round(updated.Hunger),
                    (int)Math.Round(updated.Happiness),
                    100,
                    deathTime,
                    now
                ));
            }
        }

        return result;
    }

    private async Task PublishIntegrationEventsAsync(IReadOnlyList<object> events, CancellationToken cancellationToken)
    {
        foreach (var evt in events)
        {
            switch (evt)
            {
                case CatDiedIntegrationEvent deathEvent:
                    await _vitalsPublisher.PublishCatDiedAsync(deathEvent, cancellationToken);
                    break;
                case CatStateUpdatedIntegrationEvent stateEvent:
                    await _vitalsPublisher.PublishStateUpdatedAsync(stateEvent, cancellationToken);
                    break;
            }
        }
    }
}
