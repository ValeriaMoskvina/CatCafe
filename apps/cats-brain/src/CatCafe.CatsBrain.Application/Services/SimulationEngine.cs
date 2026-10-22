using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Application.Services;

/// <summary>
/// Сервис симуляции пространственного ИИ кафе.
/// Управляет агрегатом Room, обрабатывает входящие события и транслирует исходящие события в брокер через ICatEventsPublisher.
/// </summary>
public class SimulationEngine : ISimulationEngine
{
    private readonly ICatEventsPublisher _eventsPublisher;
    private readonly ILogger<SimulationEngine> _logger;
    protected Room? Room => _room;
    private readonly Room _room;

    public SimulationEngine(ICatEventsPublisher eventsPublisher, ILogger<SimulationEngine> logger)
    {
        _eventsPublisher = eventsPublisher;
        _logger = logger;
        // TODO: Инициализировать комнату по умолчанию (или загрузить параметры карты)
        _room = null!;
    }

    public Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Создать CatAgent на Position.DefaultStart (10, 10), добавить в _room, опубликовать начальное движение
        throw new NotImplementedException("TODO: Реализовать обработку создания кота");
    }

    public Task HandleUserFeedAsync(UserFeedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Вызвать _room.FeedCat(...), отправить события изменения состояния и эффекты в воркер
        throw new NotImplementedException("TODO: Реализовать обработку кормления");
    }

    public Task HandleUserPetAsync(UserPetIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // TODO: Вызвать _room.PetCat(...), отправить события изменения состояния и эффекты в воркер
        throw new NotImplementedException("TODO: Реализовать обработку поглаживания");
    }

    public Task TickAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        // TODO: Выполнить _room.Tick(now)
        // TODO: Собрать доменные события _room.CollectAndClearDomainEvents() и отправить через _eventsPublisher
        throw new NotImplementedException("TODO: Реализовать шаг симуляции");
    }
}
