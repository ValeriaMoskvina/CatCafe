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

/// <summary>
/// Сервис расчёта динамики витальных показателей кошек.
/// Управляет сущностями CatVitals, применяет эффекты от Cat-Brain и запускает периодический пересчет деградации.
/// </summary>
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

    public Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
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

    public Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // TODO: Для каждого живого кота вызвать cat.Tick(deltaTime, now)
        // TODO: Опубликовать CatStateUpdatedIntegrationEvent и CatDiedIntegrationEvent (если погиб)
        throw new NotImplementedException("TODO: Реализовать шаг пересчета виталов всех кошек");
    }
}
