using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Domain.Entities;

public class CatVitals
{
    public const double MaxStatValue = 100.0;
    public const double MinStatValue = 0.0;
    public const double InitialHealth = 100.0;
    public const double InitialHunger = 0.0;
    public const double InitialHappiness = 100.0;

    public const double DefaultHungerRatePerSecond = 2.0 / 60.0;
    public const double DefaultHappinessDecayRatePerSecond = 1.5 / 60.0;
    public const double DefaultStarvationDamagePerSecond = 5.0 / 60.0;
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
        double happinessLoss = happinessDecayRatePerSecond * seconds / Coefficients.Happiness;
        Happiness = Math.Max(MinStatValue, Happiness - happinessLoss);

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

        bool statsChanged = Math.Abs(Health - initialHealth) > 0.0001 ||
                            Math.Abs(Hunger - initialHunger) > 0.0001 ||
                            Math.Abs(Happiness - initialHappiness) > 0.0001;

        if (statsChanged)
        {
            _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
        }

        LastUpdatedAt = now;
    }

    public DateTimeOffset? CalculateDeathTime(DateTimeOffset fromTime)
    {
        if (!IsAlive)
        {
            return DiedAt;
        }

        var satietyRate = Math.Max(0.1, Coefficients.Satiety);
        var remainingHunger = Math.Max(0.0, 100.0 - Hunger);
        var minutesToMaxHunger = (remainingHunger * satietyRate) / 2.0;
        var minutesStarvationToDeath = Health / 5.0;
        var starvationDuration = TimeSpan.FromMinutes(minutesToMaxHunger + minutesStarvationToDeath);

        var happinessRate = Math.Max(0.1, Coefficients.Happiness);
        var minutesToZeroHappiness = (Happiness * happinessRate) / 1.5;
        var minutesDepressionToDeath = Health / 5.0;
        var depressionDuration = TimeSpan.FromMinutes(minutesToZeroHappiness + minutesDepressionToDeath);

        var minDuration = starvationDuration < depressionDuration ? starvationDuration : depressionDuration;
        return fromTime.Add(minDuration);
    }

    private void MarkAsDead(DeathReason reason, DateTimeOffset now)
    {
        Health = MinStatValue;
        IsAlive = false;
        DeathReason = reason;
        DiedAt = now;
        _domainEvents.Add(new CatDiedDomainEvent(Id, reason, now));
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
