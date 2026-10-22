using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

/// <summary>
/// Агрегат помещения кафе.
/// Владеет пространственными границами комнаты и всеми котами, находящимися в ней.
/// Координирует тики симуляции, обнаружение близости для рандеву и делегирует внешние воздействия на конкретных котов.
/// </summary>
public class Room
{
    private readonly Dictionary<Guid, CatAgent> _cats = [];

    public Guid Id { get; private set; }
    public RoomBounds Bounds { get; private set; }

    public IReadOnlyCollection<CatAgent> Cats => _cats.Values;

    protected Room()
    {
    }

    /// <summary>
    /// Фабричный метод создания комнаты с заданными границами.
    /// </summary>
    public static Room Create(Guid id, RoomBounds bounds)
    {
        // TODO: Инициализировать агрегат комнаты
        throw new NotImplementedException("TODO: Реализовать создание комнаты");
    }

    /// <summary>
    /// Добавить кота в комнату.
    /// </summary>
    public void AddCat(CatAgent cat)
    {
        // TODO: Проверить валидность, добавить кота в коллекцию _cats
        throw new NotImplementedException("TODO: Реализовать добавление кота в комнату");
    }

    /// <summary>
    /// Удалить кота из комнаты (например, кот покинул кафе или умер).
    /// </summary>
    public bool RemoveCat(Guid catId)
    {
        // TODO: Если кот был в рандеву — отменить рандеву у партнера, удалить из _cats
        throw new NotImplementedException("TODO: Реализовать удаление кота из комнаты");
    }

    /// <summary>
    /// Найти кота по идентификатору.
    /// </summary>
    public bool TryGetCat(Guid catId, out CatAgent? cat)
    {
        return _cats.TryGetValue(catId, out cat);
    }

    /// <summary>
    /// Погладить кота в комнате (действие пользователя). Делегирует вызов сущности кота.
    /// </summary>
    public void PetCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Найти кота, прервать его рандеву у партнера если есть, вызвать cat.Pet(...)
        throw new NotImplementedException("TODO: Реализовать поглаживание кота через агрегат комнаты");
    }

    /// <summary>
    /// Покормить кота в комнате. Делегирует вызов сущности кота.
    /// </summary>
    public void FeedCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Найти кота, вызвать cat.Feed(...)
        throw new NotImplementedException("TODO: Реализовать кормление кота через агрегат комнаты");
    }

    /// <summary>
    /// Отправить кота спать (MVP: засыпает на текущем месте, лежанки выпилены).
    /// </summary>
    public void SendCatToSleep(Guid catId, DateTimeOffset now)
    {
        // TODO: Найти кота, вызвать cat.Sleep(now)
        throw new NotImplementedException("TODO: Реализовать отправку кота ко сну");
    }

    /// <summary>
    /// Разбудить спящего кота.
    /// </summary>
    public void WakeUpCat(Guid catId, DateTimeOffset now)
    {
        // TODO: Найти кота, вызвать cat.WakeUp(now)
        throw new NotImplementedException("TODO: Реализовать пробуждение кота");
    }

    /// <summary>
    /// Попытка инициировать рандеву между двумя котами для совместного действия (драка или ласка).
    /// </summary>
    public bool TryInitiateRendezvous(Guid initiatorId, Guid targetId, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        // TODO: Проверить доступность обоих котов (не спят, не заняты, в пределах видимости)
        // TODO: Рассчитать точку рандеву P_meet = (P_A + P_B) / 2
        // TODO: Вызвать initiator.ProposeRendezvous(...) и target.AcceptRendezvous(...)
        throw new NotImplementedException("TODO: Реализовать согласование и старт рандеву между котами");
    }

    /// <summary>
    /// Шаг дискретной симуляции комнаты:
    /// 1. Вызывает Tick у каждого кота (продвижение по траектории).
    /// 2. Для котов в фазе MovingToRendezvous проверяет сближение в точку встречи.
    ///    Если оба кота подошли близко (<= 0.5м) — переводит их в InEngagement (непосредственный бой / ласку).
    /// 3. Для свободных котов — запускает выбор нового случайного поведения/маршрута.
    /// </summary>
    public void Tick(double dt, DateTimeOffset now)
    {
        // TODO: Выполнить тик для каждого кота
        // TODO: Проверить прибытие участников рандеву в общую точку и запустить бой/ласку
        // TODO: Проверить таймауты рандеву (если один партнер застрял — отменить)
        throw new NotImplementedException("TODO: Реализовать главный шаг симуляции комнаты");
    }

    /// <summary>
    /// Собрать все накопившиеся доменные события со всех котов комнаты для последующей отправки в брокер.
    /// </summary>
    public IReadOnlyList<IDomainEvent> CollectAndClearDomainEvents()
    {
        // TODO: Собрать события из всех котов и очистить их очереди событий
        throw new NotImplementedException("TODO: Реализовать сбор доменных событий");
    }
}
