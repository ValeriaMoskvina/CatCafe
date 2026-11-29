using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Domain.Entities;

public class CatVitals
{
    private const double MaxStatValue = 100.0;
    private const double MinStatValue = 0.0;
    private const double InitialHealth = 100.0;
    private const double InitialHunger = 0.0;
    private const double InitialHappiness = 100.0;

    private const double DefaultHungerRatePerSecond = 2.0 / 60.0;
    private const double DefaultHappinessDecayRatePerSecond = 1.5 / 60.0;
    private const double DefaultStarvationDamagePerSecond = 5.0 / 60.0;
    private const double DefaultDepressionDamagePerSecond = 5.0 / 60.0;

    private readonly List<IDomainEvent> _domainEvents = [];

    private int _lastReportedHealth;
    private int _lastReportedHunger;
    private int _lastReportedHappiness;

    public Guid Id { get; private set; }
    public double Health { get; private set; }
    public double Hunger { get; private set; }
    public double Happiness { get; private set; }
    public CatCoefficients Coefficients { get; private set; }
    public bool IsAlive { get; private set; }
    public DeathReason? DeathReason { get; private set; }
    public DateTimeOffset? DiedAt { get; private set; }
    public DateTimeOffset LastUpdatedAt { get; private set; }

    public int LastReportedHealth => _lastReportedHealth;
    public int LastReportedHunger => _lastReportedHunger;
    public int LastReportedHappiness => _lastReportedHappiness;

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected CatVitals()
    {
    }

    public static CatVitals Create(Guid id, CatCoefficients coefficients, DateTimeOffset now)
    {
        return Restore(id, coefficients, InitialHealth, InitialHunger, InitialHappiness, now);
    }

    public static CatVitals Restore(
        Guid id,
        CatCoefficients coefficients,
        double health,
        double hunger,
        double happiness,
        DateTimeOffset now)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Идентификатор кота не может быть пустым.", nameof(id));
        }

        if (coefficients.Tactility <= 0.0 || coefficients.Happiness <= 0.0 || coefficients.Satiety <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficients), "Коэффициенты кота должны быть строго больше 0.");
        }

        var clampedHealth = Math.Clamp(health, MinStatValue, MaxStatValue);
        var clampedHunger = Math.Clamp(hunger, MinStatValue, MaxStatValue);
        var clampedHappiness = Math.Clamp(happiness, MinStatValue, MaxStatValue);
        var isAlive = clampedHealth > MinStatValue;

        return new CatVitals
        {
            Id = id,
            Health = clampedHealth,
            Hunger = clampedHunger,
            Happiness = clampedHappiness,
            Coefficients = coefficients,
            IsAlive = isAlive,
            DeathReason = isAlive ? null : Domain.Enums.DeathReason.Starvation,
            DiedAt = isAlive ? null : now,
            LastUpdatedAt = now,
            _lastReportedHealth = (int)Math.Round(clampedHealth),
            _lastReportedHunger = (int)Math.Round(clampedHunger),
            _lastReportedHappiness = (int)Math.Round(clampedHappiness)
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

        var seconds = deltaTime.TotalSeconds;
        var hungerIncrease = hungerRatePerSecond * seconds / Coefficients.Satiety;
        Hunger = Math.Min(MaxStatValue, Hunger + hungerIncrease);

        if (Hunger >= MaxStatValue)
        {
            var healthLoss = starvationDamagePerSecond * seconds;
            Health = Math.Max(MinStatValue, Health - healthLoss);

            if (Health <= MinStatValue)
            {
                MarkAsDead(Enums.DeathReason.Starvation, now);
            }
        }

        LastUpdatedAt = now;
    }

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

        var seconds = deltaTime.TotalSeconds;
        var happinessLoss = happinessDecayRatePerSecond * seconds / Coefficients.Happiness;
        Happiness = Math.Max(MinStatValue, Happiness - happinessLoss);

        if (Happiness <= MinStatValue)
        {
            var healthLoss = depressionDamagePerSecond * seconds;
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

        Health = Math.Clamp(Health + deltaHealth, MinStatValue, MaxStatValue);
        Hunger = Math.Clamp(Hunger + deltaHunger, MinStatValue, MaxStatValue);
        Happiness = Math.Clamp(Happiness + deltaHappiness, MinStatValue, MaxStatValue);

        LastUpdatedAt = now;

        if (Health <= MinStatValue)
        {
            var deathReason = deltaHealth < 0.0
                ? Enums.DeathReason.Injuries
                : Enums.DeathReason.Depression;

            MarkAsDead(deathReason, now);
            return;
        }

        _lastReportedHealth = (int)Math.Round(Health);
        _lastReportedHunger = (int)Math.Round(Hunger);
        _lastReportedHappiness = (int)Math.Round(Happiness);

        _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
    }

    public void Tick(
        TimeSpan deltaTime,
        DateTimeOffset now,
        double hungerRatePerSecond = DefaultHungerRatePerSecond,
        double happinessDecayRatePerSecond = DefaultHappinessDecayRatePerSecond,
        double starvationDamagePerSecond = DefaultStarvationDamagePerSecond,
        double depressionDamagePerSecond = DefaultDepressionDamagePerSecond)
    {
        if (!IsAlive || deltaTime <= TimeSpan.Zero)
        {
            return;
        }

        ApplyHungerDecay(deltaTime, now, hungerRatePerSecond, starvationDamagePerSecond);
        if (!IsAlive)
        {
            return;
        }

        ApplyHappinessDecay(deltaTime, now, happinessDecayRatePerSecond, depressionDamagePerSecond);
        if (!IsAlive)
        {
            return;
        }

        var currentRoundedHealth = (int)Math.Round(Health);
        var currentRoundedHunger = (int)Math.Round(Hunger);
        var currentRoundedHappiness = (int)Math.Round(Happiness);

        var statsChanged = currentRoundedHealth != _lastReportedHealth ||
                           currentRoundedHunger != _lastReportedHunger ||
                           currentRoundedHappiness != _lastReportedHappiness;

        if (statsChanged)
        {
            _lastReportedHealth = currentRoundedHealth;
            _lastReportedHunger = currentRoundedHunger;
            _lastReportedHappiness = currentRoundedHappiness;

            _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
        }

        LastUpdatedAt = now;
    }

    public DateTimeOffset? CalculateDeathTime(
        DateTimeOffset fromTime,
        double hungerIncreasePerMinute = 2.0,
        double happinessDecreasePerMinute = 1.5,
        double healthDamagePerMinute = 5.0)
    {
        if (!IsAlive)
        {
            return DiedAt;
        }

        var satietyRate = Math.Max(0.1, Coefficients.Satiety);
        var remainingHunger = Math.Max(0.0, 100.0 - Hunger);
        var minutesToMaxHunger = hungerIncreasePerMinute > 0.0
            ? (remainingHunger * satietyRate) / hungerIncreasePerMinute
            : double.PositiveInfinity;
        var minutesStarvationToDeath = healthDamagePerMinute > 0.0
            ? Health / healthDamagePerMinute
            : double.PositiveInfinity;
        var starvationDuration = TimeSpan.FromMinutes(minutesToMaxHunger + minutesStarvationToDeath);

        var happinessRate = Math.Max(0.1, Coefficients.Happiness);
        var minutesToZeroHappiness = happinessDecreasePerMinute > 0.0
            ? (Happiness * happinessRate) / happinessDecreasePerMinute
            : double.PositiveInfinity;
        var minutesDepressionToDeath = healthDamagePerMinute > 0.0
            ? Health / healthDamagePerMinute
            : double.PositiveInfinity;
        var depressionDuration = TimeSpan.FromMinutes(minutesToZeroHappiness + minutesDepressionToDeath);

        var minDuration = starvationDuration < depressionDuration ? starvationDuration : depressionDuration;
        return fromTime.Add(minDuration);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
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
}
