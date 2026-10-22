using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

/// <summary>
/// Агент кота в пространственной симуляции кафе.
/// Отвечает за прямолинейное движение (Dead Reckoning), принятие решений согласно характеру
/// и координацию парных взаимодействий (Lick, Fight). Состояние сна отсутствует (коты не спят).
/// </summary>
public class CatAgent
{
    private readonly List<IDomainEvent> _domainEvents = [];
    public long MovementVersion { get; private set; } = 1;

    public Guid Id { get; private set; }
    public CatCharacter Character { get; private set; }
    public CatCoefficients Coefficients { get; private set; }
    public CatMovement Movement { get; private set; }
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
    /// Фабричный метод создания агента кота со спавном в точке по умолчанию (10, 10).
    /// </summary>
    public static CatAgent Create(
        Guid id,
        CatCharacter character,
        CatCoefficients coefficients,
        Position? initialPosition = null,
        DateTimeOffset? now = null)
    {
        // TODO: Инициализировать кота со спавном на Position.DefaultStart (10, 10), в состоянии Stand
        throw new NotImplementedException("TODO: Реализовать создание кота");
    }

    /// <summary>
    /// Начать прямолинейное движение к целевой точке по модели Dead Reckoning.
    /// Инкрементирует MovementVersion и генерирует CatMovementUpdatedDomainEvent.
    /// </summary>
    public void StartWalking(Position targetPosition, double speed, DateTimeOffset now)
    {
        // TODO: Рассчитать текущую точку P(t), обновить StartPosition = P(t), TargetPosition = targetPosition
        // TODO: Инкрементировать _movementVersion, обновить Movement, эмитить CatMovementUpdatedDomainEvent
        throw new NotImplementedException("TODO: Реализовать начало движения");
    }

    /// <summary>
    /// Остановить движение и перейти в состояние ожидания (Stand).
    /// </summary>
    public void Stop(DateTimeOffset now)
    {
        // TODO: Зафиксировать текущую интерполированную позицию как Start/Target, инкрементировать версию
        // TODO: Эмитить CatMovementUpdatedDomainEvent со статусом Stand
        throw new NotImplementedException("TODO: Реализовать остановку кота");
    }

    /// <summary>
    /// Инициировать рандеву для встречи с другим котом (Fight или Lick).
    /// </summary>
    public void ProposeRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        // TODO: Зафиксировать партнера, точку рандеву, установить RendezvousState = MovingToRendezvous
        // TODO: Начать движение к точке meetingPoint
        throw new NotImplementedException("TODO: Реализовать инициацию рандеву");
    }

    /// <summary>
    /// Принять приглашение на рандеву от другого кота и начать движение к общей точке встречи.
    /// </summary>
    public void AcceptRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        // TODO: Принять рандеву, зафиксировать партнера и начать движение к meetingPoint
        throw new NotImplementedException("TODO: Реализовать принятие рандеву");
    }

    /// <summary>
    /// Начать физическое взаимодействие (Fight или Lick), когда оба кота достигли точки рандеву.
    /// Передает эффект в Cat-Worker через CatVitalsEffectDomainEvent.
    /// </summary>
    public void StartEngagement(CatActionType engagementType, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Установить RendezvousState = InEngagement, CurrentAction = engagementType
        // TODO: Эмитить CatActionStartedDomainEvent (на Server/Фронтенд)
        // TODO: Эмитить CatVitalsEffectDomainEvent (в Cat-Worker для урона или счастья)
        throw new NotImplementedException("TODO: Реализовать старт взаимодействия");
    }

    /// <summary>
    /// Завершить взаимодействие по истечении времени.
    /// </summary>
    public void CompleteEngagement(DateTimeOffset now)
    {
        // TODO: Сбросить EngagedWithCatId, RendezvousState = None, перейти в Stand
        // TODO: Эмитить CatActionEndedDomainEvent
        throw new NotImplementedException("TODO: Реализовать завершение взаимодействия");
    }

    /// <summary>
    /// Отменить текущее рандеву или бой при прерывании внешним событием или таймауте.
    /// </summary>
    public void CancelEngagement(DateTimeOffset now)
    {
        // TODO: Сбросить партнерство, вернуть кота в Stand
        throw new NotImplementedException("TODO: Реализовать отмену рандеву");
    }

    /// <summary>
    /// Поглаживание человеком (действие игрока).
    /// Прерывает текущее движение или бой, переводит в Pet и передает эффект в Cat-Worker.
    /// </summary>
    public void Pet(DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Прервать движение/взаимодействие, перевести в Pet
        // TODO: Эмитить CatActionStartedDomainEvent и CatVitalsEffectDomainEvent (PlayerPet)
        throw new NotImplementedException("TODO: Реализовать поглаживание кота");
    }

    /// <summary>
    /// Кормление кота (действие игрока или подход к миске).
    /// Переводит в Eat и передает эффект в Cat-Worker.
    /// </summary>
    public void Feed(DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Перевести в Eat, эмитить CatActionStartedDomainEvent и CatVitalsEffectDomainEvent (EatingFood)
        throw new NotImplementedException("TODO: Реализовать кормление кота");
    }

    /// <summary>
    /// Шаг локальной симуляции агента (проверка завершения пути Dead Reckoning и таймеров действий).
    /// </summary>
    public void Tick(DateTimeOffset now)
    {
        // TODO: Проверить завершение движения HasReachedTarget(now) -> если достиг, перейти в Stand
        // TODO: Проверить истечение времени текущего действия (ActionExpiresAt <= now) -> CompleteEngagement или завершить Eat/Pet
        throw new NotImplementedException("TODO: Реализовать шаг симуляции кота");
    }

    /// <summary>
    /// Очистить очередь накопленных доменных событий.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
