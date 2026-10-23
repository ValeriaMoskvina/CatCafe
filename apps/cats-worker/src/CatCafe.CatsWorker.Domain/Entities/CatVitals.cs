using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Domain.Entities;

/// <summary>
/// Доменная сущность физиологического состояния кота.
/// Управляет показателями здоровья (Health), голода (Hunger), счастья (Happiness),
/// рассчитывает естественную деградацию показателей со временем и фиксирует факт смерти кота.
/// </summary>
public class CatVitals
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public double Health { get; private set; }
    public double Hunger { get; private set; }
    public double Happiness { get; private set; }
    public CatCoefficients Coefficients { get; private set; }
    public bool IsAlive { get; private set; }
    public DeathReason? DeathReason { get; private set; }
    public DateTimeOffset? DiedAt { get; private set; }
    public DateTimeOffset LastUpdatedAt { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected CatVitals()
    {
    }

    /// <summary>
    /// Фабричный метод создания показателей нового кота (100% Health, 0% Hunger, 100% Happiness).
    /// </summary>
    public static CatVitals Create(Guid id, CatCoefficients coefficients, DateTimeOffset now)
    {
        // TODO: Инициализировать показатели нового кота (Health = 100, Hunger = 0, Happiness = 100, IsAlive = true)
        throw new NotImplementedException("TODO: Реализовать создание виталов кота");
    }

    /// <summary>
    /// Применить естественный прирост голода за промежуток времени <paramref name="deltaTime"/>.
    /// Учитывает коэффициент сытости Satiety. Если голод достигает 100%, здоровье начинает снижаться.
    /// </summary>
    public void ApplyHungerDecay(TimeSpan deltaTime, DateTimeOffset now)
    {
        // TODO: Увеличить Hunger на основе Satiety; если Hunger == 100 — нанести урон Health
        throw new NotImplementedException("TODO: Реализовать деградацию сытости");
    }

    /// <summary>
    /// Применить естественное падение настроения за промежуток времени <paramref name="deltaTime"/>.
    /// Учитывает коэффициент радости Happiness. Если счастье падает до 0, кот тоскует и теряет здоровье!
    /// </summary>
    public void ApplyHappinessDecay(TimeSpan deltaTime, DateTimeOffset now)
    {
        // TODO: Уменьшить Happiness; если Happiness <= 0 — нанести урон Health (смерть от тоски)
        throw new NotImplementedException("TODO: Реализовать деградацию настроения");
    }

    /// <summary>
    /// Применить внешний эффект от действий (поглаживание игрока, еда, вылизывание, урон от драки).
    /// </summary>
    public void ApplyEffect(double deltaHealth, double deltaHunger, double deltaHappiness, string reason, DateTimeOffset now)
    {
        // TODO: Если кот мертв — проигнорировать
        // TODO: Применить изменения к Health, Hunger, Happiness с учетом границ [0, 100] и коэффициентов
        // TODO: Проверить смерть кота (Health <= 0) и эмитить CatVitalsUpdatedDomainEvent
        throw new NotImplementedException("TODO: Реализовать применение внешнего эффекта");
    }

    /// <summary>
    /// Шаг дискретного обновления виталов кота:
    /// 1. Применяет деградацию голода и счастья.
    /// 2. Проверяет критические состояния (Hunger == 100, Happiness == 0).
    /// 3. Фиксирует факт смерти при Health <= 0 (эмитит CatDiedDomainEvent).
    /// 4. Эмитит CatVitalsUpdatedDomainEvent при изменении статов.
    /// </summary>
    public void Tick(TimeSpan deltaTime, DateTimeOffset now)
    {
        // TODO: Выполнить ApplyHungerDecay и ApplyHappinessDecay
        // TODO: Если Health <= 0 — зафиксировать смерть IsAlive = false, DeathReason, эмитить CatDiedDomainEvent
        throw new NotImplementedException("TODO: Реализовать шаг пересчета виталов");
    }

    /// <summary>
    /// Очистить очередь накопленных доменных событий.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
