using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

/// <summary>
/// Агент кота в пространственной симуляции кафе.
/// Отвечает за своё текущее пространственное состояние, перемещение,
/// жизненный цикл действий (сон, еда, поглаживание) и координацию рандеву с другими котами.
/// </summary>
public class CatAgent
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public Position Position { get; private set; }
    public Position? TargetPosition { get; private set; }
    public double Speed { get; private set; }
    public CatActionType CurrentAction { get; private set; }
    public RendezvousState RendezvousState { get; private set; }
    public Guid? EngagedWithCatId { get; private set; }
    public Position? RendezvousPoint { get; private set; }
    public DateTimeOffset ActionStartedAt { get; private set; }
    public DateTimeOffset? ActionExpiresAt { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected CatAgent()
    {
    }

    /// <summary>
    /// Фабричный метод создания нового агента кота.
    /// </summary>
    public static CatAgent Create(Guid id, Position initialPosition, double speed = 1.0, DateTimeOffset? now = null)
    {
        // TODO: Инициализировать свойства кота в начальном состоянии Standing на заданной позиции
        throw new NotImplementedException("TODO: Реализовать фабричный метод создания кота");
    }

    /// <summary>
    /// Начать движение к целевой позиции с заданной скоростью.
    /// </summary>
    public void StartMoving(Position targetPosition, double speed, DateTimeOffset now)
    {
        // TODO: Установить TargetPosition, Speed, сменить CurrentAction на Walking, эмитить CatMovementStartedDomainEvent
        throw new NotImplementedException("TODO: Реализовать начало движения");
    }

    /// <summary>
    /// Остановить текущее движение и перейти в состояние ожидания (Standing).
    /// </summary>
    public void StopMoving(DateTimeOffset now)
    {
        // TODO: Очистить TargetPosition, перевести в Standing, эмитить CatActionChangedDomainEvent
        throw new NotImplementedException("TODO: Реализовать остановку кота");
    }

    /// <summary>
    /// Инициировать рандеву с другим котом (пойти в общую точку для боя или ласки).
    /// </summary>
    public void ProposeRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        // TODO: Зафиксировать партнера EngagedWithCatId, RendezvousPoint, RendezvousState = MovingToRendezvous, начать движение
        throw new NotImplementedException("TODO: Реализовать инициацию рандеву");
    }

    /// <summary>
    /// Принять приглашение на рандеву от другого кота и начать движение к общей точке.
    /// </summary>
    public void AcceptRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        // TODO: Принять рандеву, зафиксировать EngagedWithCatId, RendezvousPoint, начать движение к meetingPoint
        throw new NotImplementedException("TODO: Реализовать принятие рандеву");
    }

    /// <summary>
    /// Начать непосредственное физическое взаимодействие (бой / ласка), когда оба кота достигли точки рандеву.
    /// </summary>
    public void StartEngagement(CatActionType engagementType, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Установить RendezvousState = InEngagement, сменить CurrentAction на Fighting/Cuddling, рассчитать ActionExpiresAt
        throw new NotImplementedException("TODO: Реализовать переход в непосредственное взаимодействие");
    }

    /// <summary>
    /// Завершить взаимодействие по истечении времени и сбросить состояние рандеву.
    /// </summary>
    public void CompleteEngagement(DateTimeOffset now)
    {
        // TODO: Сбросить EngagedWithCatId, RendezvousState = None, RendezvousPoint = null, перейти в Standing
        throw new NotImplementedException("TODO: Реализовать корректное завершение взаимодействия");
    }

    /// <summary>
    /// Отменить текущее рандеву или бой при прерывании внешним событием или таймауте.
    /// </summary>
    public void CancelEngagement(DateTimeOffset now)
    {
        // TODO: Атомарно сбросить партнерство и вернуть кота в Standing
        throw new NotImplementedException("TODO: Реализовать отмену рандеву");
    }

    /// <summary>
    /// Действие человека: погладить кота. Прерывает движение, бой или сон.
    /// </summary>
    public void Pet(DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Прервать текущее действие, отменить рандеву при наличии, установить CurrentAction = BeingPetted
        throw new NotImplementedException("TODO: Реализовать обработку поглаживания кота");
    }

    /// <summary>
    /// Действие: покормить кота.
    /// </summary>
    public void Feed(DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Перевести кота в состояние Eating на заданную длительность
        throw new NotImplementedException("TODO: Реализовать кормление кота");
    }

    /// <summary>
    /// Уложить кота спать прямо на текущем месте (MVP: лежанки выпилены, коты спят где попало).
    /// </summary>
    public void Sleep(DateTimeOffset now, TimeSpan? duration = null)
    {
        // TODO: Остановить движение, отменить активные рандеву, перевести в Sleeping на текущей позиции Position
        throw new NotImplementedException("TODO: Реализовать засыпание кота на месте");
    }

    /// <summary>
    /// Разбудить кота (по внешнему сигналу полного восстановления энергии или по истечении времени).
    /// </summary>
    public void WakeUp(DateTimeOffset now)
    {
        // TODO: Если кот спал, перевести в Standing, очистить таймер действия, эмитить событие смены действия
        throw new NotImplementedException("TODO: Реализовать пробуждение кота");
    }

    /// <summary>
    /// Шаг локальной симуляции агента (перемещение по вектору скорости, проверка истечения таймеров действий).
    /// </summary>
    public void Tick(double dt, DateTimeOffset now)
    {
        // TODO: Если кот в пути (Walking / MovingToRendezvous) — продвинуть Position к TargetPosition
        // TODO: Если время текущего действия истекло (ActionExpiresAt <= now) — перевести в Standing или CompleteEngagement
        throw new NotImplementedException("TODO: Реализовать шаг симуляции кота");
    }

    /// <summary>
    /// Очистить накопленные доменные события после их отправки/обработки.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
