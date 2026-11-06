using System.Collections.Concurrent;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Domain.Entities;
using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Application.Services;

public class VitalsEngine : IVitalsEngine
{
    private readonly ICatVitalsPublisher _vitalsPublisher;
    private readonly ILogger<VitalsEngine> _logger;
    private readonly ConcurrentDictionary<Guid, CatVitals> _cats = new();
    private readonly ConcurrentDictionary<Guid, byte> _processedActionIds = new();

    public IReadOnlyCollection<CatVitals> Cats => _cats.Values.ToList().AsReadOnly();

    public VitalsEngine(ICatVitalsPublisher vitalsPublisher, ILogger<VitalsEngine> logger)
    {
        _vitalsPublisher = vitalsPublisher;
        _logger = logger;
    }

    public async Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var coefficients = @event.Coefficients != null
            ? new CatCoefficients(@event.Coefficients.Tactility, @event.Coefficients.Happiness, @event.Coefficients.Satiety)
            : CatCoefficients.Default;

        var vitals = CatVitals.Create(@event.CatId, coefficients, @event.OccurredOn);
        _cats[@event.CatId] = vitals;

        var deathTime = vitals.CalculateDeathTime(@event.OccurredOn);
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

    public Task HandleCatCreatedAsync(Contracts.CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var coefficients = new CatCoefficientsDto(
            (float)@event.Coefficients.Tactility,
            (float)@event.Coefficients.Happiness,
            (float)@event.Coefficients.Satiety
        );

        var mapped = new CatCreatedIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            @event.OwnerId,
            @event.Name,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            coefficients,
            new PositionDto(10f, 10f),
            @event.CreatedAt
        );

        return HandleCatCreatedAsync(mapped, cancellationToken);
    }

    public async Task HandleCatFedAsync(CatFedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!_cats.TryGetValue(@event.CatId, out var vitals) || !vitals.IsAlive)
        {
            return;
        }

        vitals.ApplyEffect(0.0, -30.0, 10.0, VitalsEffectReason.EatingFood.ToString(), @event.OccurredOn);
        await FlushVitalsEventsAsync(vitals, @event.OccurredOn, cancellationToken);
    }

    public async Task HandleCatPettedAsync(CatPettedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!_cats.TryGetValue(@event.CatId, out var vitals) || !vitals.IsAlive)
        {
            return;
        }

        var happinessDelta = 15.0 * Math.Max(0.5, vitals.Coefficients.Tactility);
        vitals.ApplyEffect(0.0, 0.0, happinessDelta, VitalsEffectReason.PlayerPet.ToString(), @event.OccurredOn);
        await FlushVitalsEventsAsync(vitals, @event.OccurredOn, cancellationToken);
    }

    public async Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event.ActionId != Guid.Empty && !_processedActionIds.TryAdd(@event.ActionId, 0))
        {
            return;
        }

        if (!_cats.TryGetValue(@event.CatId, out var vitals) || !vitals.IsAlive)
        {
            return;
        }

        vitals.ApplyEffect(@event.DeltaHealth, @event.DeltaHunger, @event.DeltaHappiness, @event.Reason, @event.OccurredOn);
        await FlushVitalsEventsAsync(vitals, @event.OccurredOn, cancellationToken);
    }

    public Task HandleVitalsEffectAsync(Contracts.CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var mapped = new CatVitalsEffectIntegrationEvent(
            Guid.NewGuid(),
            @event.CatId,
            Guid.NewGuid(),
            @event.Reason,
            (int)Math.Round(@event.DeltaHealth),
            (int)Math.Round(@event.DeltaHunger),
            (int)Math.Round(@event.DeltaHappiness),
            @event.Timestamp
        );

        return HandleVitalsEffectAsync(mapped, cancellationToken);
    }

    public async Task HandleActionChangedAsync(CatActionChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event.ActionId != Guid.Empty && !_processedActionIds.TryAdd(@event.ActionId, 0))
        {
            return;
        }

        if (string.Equals(@event.Action, "Fight", StringComparison.OrdinalIgnoreCase))
        {
            if (_cats.TryGetValue(@event.ActorCatId, out var actor) && actor.IsAlive)
            {
                actor.ApplyEffect(-10.0, 5.0, -10.0, VitalsEffectReason.FightDamage.ToString(), @event.OccurredOn);
                await FlushVitalsEventsAsync(actor, @event.OccurredOn, cancellationToken);
            }

            if (_cats.TryGetValue(@event.TargetCatId, out var target) && target.IsAlive)
            {
                target.ApplyEffect(-10.0, 5.0, -10.0, VitalsEffectReason.FightDamage.ToString(), @event.OccurredOn);
                await FlushVitalsEventsAsync(target, @event.OccurredOn, cancellationToken);
            }
        }
        else if (string.Equals(@event.Action, "Lick", StringComparison.OrdinalIgnoreCase))
        {
            if (_cats.TryGetValue(@event.ActorCatId, out var actor) && actor.IsAlive)
            {
                actor.ApplyEffect(0.0, 0.0, 10.0, VitalsEffectReason.LickingBoost.ToString(), @event.OccurredOn);
                await FlushVitalsEventsAsync(actor, @event.OccurredOn, cancellationToken);
            }

            if (_cats.TryGetValue(@event.TargetCatId, out var target) && target.IsAlive)
            {
                target.ApplyEffect(0.0, 0.0, 10.0, VitalsEffectReason.LickingBoost.ToString(), @event.OccurredOn);
                await FlushVitalsEventsAsync(target, @event.OccurredOn, cancellationToken);
            }
        }
    }

    public async Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        foreach (var vitals in _cats.Values)
        {
            if (!vitals.IsAlive)
            {
                continue;
            }

            vitals.Tick(deltaTime, now);
            await FlushVitalsEventsAsync(vitals, now, cancellationToken);
        }
    }

    private async Task FlushVitalsEventsAsync(CatVitals vitals, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var domainEvents = vitals.DomainEvents.ToList();
        vitals.ClearDomainEvents();

        foreach (var domainEvent in domainEvents)
        {
            if (domainEvent is CatDiedDomainEvent died)
            {
                var deathEvent = new CatDiedIntegrationEvent(
                    Guid.NewGuid(),
                    died.CatId,
                    died.DiedAt,
                    died.Reason.ToString(),
                    now
                );
                await _vitalsPublisher.PublishCatDiedAsync(deathEvent, cancellationToken);
            }
            else if (domainEvent is CatVitalsUpdatedDomainEvent updated)
            {
                var deathTime = vitals.CalculateDeathTime(now);
                var stateEvent = new CatStateUpdatedIntegrationEvent(
                    Guid.NewGuid(),
                    updated.CatId,
                    (int)Math.Round(updated.Health),
                    (int)Math.Round(updated.Hunger),
                    (int)Math.Round(updated.Happiness),
                    100,
                    deathTime,
                    now
                );
                await _vitalsPublisher.PublishStateUpdatedAsync(stateEvent, cancellationToken);
            }
        }
    }
}
