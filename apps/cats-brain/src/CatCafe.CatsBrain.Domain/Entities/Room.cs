using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

/// <summary>
/// Агрегат помещения кафе.
/// Владеет пространственными границами комнаты ($100 \times 100$) и всеми котами, находящимися в ней.
/// Отвечает за координацию шагов симуляции (Tick), детектирование сближений ($D \le 2.0$ м)
/// для инициации драк (Fight) или ласк (Lick) и трансляцию внешних воздействий игрока (Feed, Pet).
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
    /// Фабричный метод создания комнаты с заданными границами (по умолчанию $100 \times 100$).
    /// </summary>
    public static Room Create(Guid id, RoomBounds? bounds = null)
    {
        // TODO: Инициализировать агрегат комнаты с границами (по умолчанию 0..100 по X и Y)
        throw new NotImplementedException("TODO: Реализовать создание комнаты");
    }

    /// <summary>
    /// Добавить кота в комнату.
    /// </summary>
    public void AddCat(CatAgent cat)
    {
        // TODO: Добавить кота в коллекцию _cats
        throw new NotImplementedException("TODO: Реализовать добавление кота в комнату");
    }

    /// <summary>
    /// Удалить кота из комнаты (погиб или ушел).
    /// </summary>
    public bool RemoveCat(Guid catId)
    {
        // TODO: Если кот был в рандеву — отменить рандеву у партнера, удалить из _cats
        throw new NotImplementedException("TODO: Реализовать удаление кота из комнаты");
    }

    /// <summary>
    /// Получить кота по Id.
    /// </summary>
    public bool TryGetCat(Guid catId, out CatAgent? cat)
    {
        return _cats.TryGetValue(catId, out cat);
    }

    /// <summary>
    /// Погладить кота (действие игрока). Делегирует в cat.Pet(...).
    /// </summary>
    public void PetCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Найти кота, прервать его рандеву у партнера при наличии, вызвать cat.Pet(...)
        throw new NotImplementedException("TODO: Реализовать поглаживание кота");
    }

    /// <summary>
    /// Покормить кота (действие игрока). Делегирует в cat.Feed(...).
    /// </summary>
    public void FeedCat(Guid catId, DateTimeOffset now, TimeSpan duration)
    {
        // TODO: Найти кота, вызвать cat.Feed(...)
        throw new NotImplementedException("TODO: Реализовать кормление кота");
    }

    /// <summary>
    /// Детекция сближений (Encounters) между парами котов:
    /// если расстояние D <= 2.0 м, и коты свободны — запустить Fight (если есть агрессивный) или Lick (если добрые).
    /// </summary>
    public void CheckEncounters(DateTimeOffset now)
    {
        // TODO: Рассчитать расчетные позиции котов через CalculateCurrentPosition(now)
        // TODO: Найти пары на расстоянии <= 2.0м и инициировать рандеву в точке P_meet = (P_A + P_B) / 2
        throw new NotImplementedException("TODO: Реализовать детекцию встреч кошек");
    }

    /// <summary>
    /// Главный шаг дискретной симуляции комнаты (запускается по таймеру):
    /// 1. Вызывает Tick у каждого кота (проверка достижения целей Dead Reckoning и таймеров).
    /// 2. Для участников рандеву проверяет сближение в точку встречи и переводит в InEngagement.
    /// 3. Вызывает CheckEncounters для поиска новых пар.
    /// 4. Для стоящих котов (Stand) с истекшим временем ожидания выбирает новую цель и запускает StartWalking.
    /// </summary>
    public void Tick(DateTimeOffset now)
    {
        // TODO: Выполнить тик для всех кошек
        // TODO: Проверить прибытие в точку рандеву и перевести в Fight / Lick
        // TODO: Проверить новые сближения CheckEncounters(now)
        // TODO: Назначить новые случайные цели для свободных кошек
        throw new NotImplementedException("TODO: Реализовать главный шаг симуляции комнаты");
    }

    /// <summary>
    /// Собрать и очистить доменные события со всех кошек комнаты.
    /// </summary>
    public IReadOnlyList<IDomainEvent> CollectAndClearDomainEvents()
    {
        // TODO: Собрать события от всех котов в единый список и очистить их внутренние коллекции
        throw new NotImplementedException("TODO: Реализовать сбор доменных событий комнаты");
    }
}
