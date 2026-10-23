using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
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
    private readonly ConcurrentDictionary<Guid, CatVitals> _cats = new();

    public int TrackedCatsCount => _cats.Count;

    public IReadOnlyCollection<CatVitals> TrackedCats => _cats.Values.ToList().AsReadOnly();

    public VitalsEngine(ICatVitalsPublisher vitalsPublisher, ILogger<VitalsEngine> logger)
    {
        _vitalsPublisher = vitalsPublisher;
        _logger = logger;
    }

    /// <summary>
    /// Потокобезопасное добавление кота в реестр отслеживания.
    /// </summary>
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

    /// <summary>
    /// Потокобезопасный поиск кота по идентификатору.
    /// </summary>
    public bool TryGetCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals)
    {
        return _cats.TryGetValue(catId, out vitals);
    }

    /// <summary>
    /// Потокобезопасное удаление кота из реестра отслеживания.
    /// </summary>
    public bool TryRemoveCat(Guid catId, [NotNullWhen(true)] out CatVitals? vitals)
    {
        var removed = _cats.TryRemove(catId, out vitals);
        if (removed)
        {
            _logger.LogInformation("Кот {CatId} удален из реестра отслеживания виталов", catId);
        }

        return removed;
    }

    public Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var vitals = CatVitals.Create(@event.CatId, @event.Coefficients, @event.CreatedAt);
        var added = TryAddCat(vitals);
        if (!added)
        {
            _logger.LogWarning("Кот {CatId} уже отслеживается в VitalsEngine", @event.CatId);
        }
        else
        {
            _logger.LogInformation("Кот {CatId} ({CatName}) успешно зарегистрирован в VitalsEngine", @event.CatId, @event.Name);
        }

        return Task.CompletedTask;
    }

    public Task HandleVitalsEffectAsync(CatVitalsEffectIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Будет реализовано в подзадаче 2.3
        throw new NotImplementedException("TODO: Реализовать применение внешнего эффекта к виталам (подзадача 2.3)");
    }

    public Task TickAsync(TimeSpan deltaTime, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // TODO: Будет реализовано в подзадаче 2.4
        throw new NotImplementedException("TODO: Реализовать шаг пересчета виталов всех кошек (подзадача 2.4)");
    }
}
