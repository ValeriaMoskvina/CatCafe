using CatCafe.CatsWorker.Application.Contracts;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Domain.Entities;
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
    private readonly Dictionary<Guid, CatVitals> _cats = [];

    public IReadOnlyCollection<CatVitals> Cats => _cats.Values;

    public VitalsEngine(ICatVitalsPublisher vitalsPublisher, ILogger<VitalsEngine> logger)
    {
        _vitalsPublisher = vitalsPublisher;
        _logger = logger;
    }

    public Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Создать CatVitals.Create(@event.CatId, @event.Coefficients, @event.CreatedAt) и добавить в _cats
        throw new NotImplementedException("TODO: Реализовать обработку создания кота в воркере");
    }

    public Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Найти кота в _cats, вызвать cat.ApplyEffect(...) и опубликовать изменения через _vitalsPublisher
        throw new NotImplementedException("TODO: Реализовать применение внешнего эффекта к виталам");
    }

    public Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // TODO: Для каждого живого кота вызвать cat.Tick(deltaTime, now)
        // TODO: Опубликовать CatStateUpdatedIntegrationEvent и CatDiedIntegrationEvent (если погиб)
        throw new NotImplementedException("TODO: Реализовать шаг пересчета виталов всех кошек");
    }
}
