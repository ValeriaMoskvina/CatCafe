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
    public const double MaxStatValue = 100.0;
    public const double MinStatValue = 0.0;
    public const double InitialHealth = 100.0;
    public const double InitialHunger = 0.0;
    public const double InitialHappiness = 100.0;

    /// <summary>
    /// Базовая скорость роста голода (в процентах в секунду, соответствует 2% в минуту).
    /// </summary>
    public const double DefaultHungerRatePerSecond = 2.0 / 60.0;

    /// <summary>
    /// Базовая скорость падения счастья (в процентах в секунду, соответствует 1.5% в минуту).
    /// </summary>
    public const double DefaultHappinessDecayRatePerSecond = 1.5 / 60.0;

    /// <summary>
    /// Скорость урона здоровью при истощении (5% в минуту при голоде = 100%).
    /// </summary>
    public const double DefaultStarvationDamagePerSecond = 5.0 / 60.0;

    /// <summary>
    /// Скорость урона здоровью при депрессии (5% в минуту при счастье = 0%).
    /// </summary>
    public const double DefaultDepressionDamagePerSecond = 5.0 / 60.0;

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
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Идентификатор кота не может быть пустым.", nameof(id));
        }

        if (coefficients.Tactility <= 0.0 || coefficients.Happiness <= 0.0 || coefficients.Satiety <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficients), "Коэффициенты кота должны быть строго больше 0.");
        }

        return new CatVitals
        {
            Id = id,
            Health = InitialHealth,
            Hunger = InitialHunger,
            Happiness = InitialHappiness,
            Coefficients = coefficients,
            IsAlive = true,
            DeathReason = null,
            DiedAt = null,
            LastUpdatedAt = now
        };
    }

    /// <summary>
    /// Применить естественный прирост голода за промежуток времени <paramref name="deltaTime"/>.
    /// Учитывает коэффициент сытости Satiety. Если голод достигает 100%, здоровье начинает снижаться.
    /// </summary>
    public void ApplyHungerDecay(
        TimeSpan deltaTime,
        DateTimeOffset now,
        double hungerRatePerSecond = DefaultHungerRatePerSecond,
        double starvationDamagePerSecond = DefaultStarvationDamagePerSecond)
    {
        if (!IsAlive || deltaTime <= TimeSpan.Zero)
        {
            return;
        }

        double seconds = deltaTime.TotalSeconds;

        // Прирост голода обратно пропорционален коэффициенту сытости
        double hungerIncrease = hungerRatePerSecond * seconds / Coefficients.Satiety;
        Hunger = Math.Min(MaxStatValue, Hunger + hungerIncrease);

        // Если кот голодает на 100%, наносится урон здоровью от истощения
        if (Hunger >= MaxStatValue)
        {
            double healthLoss = starvationDamagePerSecond * seconds;
            Health = Math.Max(MinStatValue, Health - healthLoss);

            if (Health <= MinStatValue)
            {
                MarkAsDead(Enums.DeathReason.Starvation, now);
            }
        }

        LastUpdatedAt = now;
    }

    private void MarkAsDead(DeathReason reason, DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        Health = MinStatValue;
        IsAlive = false;
        DeathReason = reason;
        DiedAt = now;
        _domainEvents.Add(new CatDiedDomainEvent(Id, reason, now));
    }

    /// <summary>
    /// Применить естественное падение настроения за промежуток времени <paramref name="deltaTime"/>.
    /// Учитывает коэффициент радости Happiness. Если счастье падает до 0, кот тоскует и теряет здоровье!
    /// </summary>
    public void ApplyHappinessDecay(
        TimeSpan deltaTime,
        DateTimeOffset now,
        double happinessDecayRatePerSecond = DefaultHappinessDecayRatePerSecond,
        double depressionDamagePerSecond = DefaultDepressionDamagePerSecond)
    {
        if (!IsAlive || deltaTime <= TimeSpan.Zero)
        {
            return;
        }

        double seconds = deltaTime.TotalSeconds;

        // Падение настроения обратно пропорционально коэффициенту радости
        double happinessLoss = happinessDecayRatePerSecond * seconds / Coefficients.Happiness;
        Happiness = Math.Max(MinStatValue, Happiness - happinessLoss);

        // Критическое правило выживания: тоска смертельна, при Happiness <= 0 теряем здоровье
        if (Happiness <= MinStatValue)
        {
            double healthLoss = depressionDamagePerSecond * seconds;
            Health = Math.Max(MinStatValue, Health - healthLoss);

            if (Health <= MinStatValue)
            {
                MarkAsDead(Enums.DeathReason.Depression, now);
            }
        }

        LastUpdatedAt = now;
    }

    /// <summary>
    /// Применить внешний эффект от действий (поглаживание игрока, еда, вылизывание, урон от драки).
    /// </summary>
    public void ApplyEffect(
        double deltaHealth,
        double deltaHunger,
        double deltaHappiness,
        string reason,
        DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        // Если это поглаживание игрока и счастье увеличивается — учитываем коэффициент тактильности
        double adjustedDeltaHappiness = deltaHappiness;
        if (deltaHappiness > 0.0 && reason.Contains("Pet", StringComparison.OrdinalIgnoreCase))
        {
            adjustedDeltaHappiness *= Coefficients.Tactility;
        }

        Health = Math.Clamp(Health + deltaHealth, MinStatValue, MaxStatValue);
        Hunger = Math.Clamp(Hunger + deltaHunger, MinStatValue, MaxStatValue);
        Happiness = Math.Clamp(Happiness + adjustedDeltaHappiness, MinStatValue, MaxStatValue);

        LastUpdatedAt = now;

        if (Health <= MinStatValue)
        {
            Enums.DeathReason deathReason = deltaHealth < 0.0
                ? Enums.DeathReason.Injuries
                : Enums.DeathReason.Depression;

            MarkAsDead(deathReason, now);
            return;
        }

        _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
    }

    /// <summary>
    /// Шаг дискретного обновления виталов кота:
    /// 1. Применяет деградацию голода и счастья.
    /// 2. Проверяет критические состояния (Hunger == 100, Happiness == 0) и наносит урон.
    /// 3. Фиксирует факт смерти при Health <= 0 (эмитит CatDiedDomainEvent).
    /// 4. Эмитит CatVitalsUpdatedDomainEvent при изменении статов.
    /// </summary>
    public void Tick(TimeSpan deltaTime, DateTimeOffset now)
    {
        if (!IsAlive || deltaTime <= TimeSpan.Zero)
        {
            return;
        }

        double initialHealth = Health;
        double initialHunger = Hunger;
        double initialHappiness = Happiness;

        ApplyHungerDecay(deltaTime, now);

        if (!IsAlive)
        {
            return;
        }

        ApplyHappinessDecay(deltaTime, now);

        if (!IsAlive)
        {
            return;
        }

        // Если кот остался жив и показатели изменились — генерируем событие обновления
        bool statsChanged = Math.Abs(Health - initialHealth) > 0.0001 ||
                            Math.Abs(Hunger - initialHunger) > 0.0001 ||
                            Math.Abs(Happiness - initialHappiness) > 0.0001;

        if (statsChanged)
        {
            _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
        }

        LastUpdatedAt = now;
    }

    /// <summary>
    /// Очистить очередь накопленных доменных событий.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
