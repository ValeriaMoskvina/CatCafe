using CatCafe.CatsWorker.Domain.Enums;
using CatCafe.CatsWorker.Domain.Events;
using CatCafe.CatsWorker.Domain.ValueObjects;

namespace CatCafe.CatsWorker.Domain.Entities;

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

    public static CatVitals Create(Guid id, CatCoefficients coefficients, DateTimeOffset now)
    {
        return new CatVitals
        {
            Id = id,
            Health = 100.0,
            Hunger = 0.0,
            Happiness = 100.0,
            Coefficients = coefficients,
            IsAlive = true,
            DeathReason = null,
            DiedAt = null,
            LastUpdatedAt = now
        };
    }

    public void ApplyHungerDecay(TimeSpan deltaTime, DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        var satietyRate = Math.Max(0.1, Coefficients.Satiety);
        var hungerDelta = (deltaTime.TotalMinutes * 2.0) / satietyRate;
        Hunger = Math.Clamp(Hunger + hungerDelta, 0.0, 100.0);

        if (Hunger >= 100.0)
        {
            var healthDelta = deltaTime.TotalMinutes * 5.0;
            Health = Math.Clamp(Health - healthDelta, 0.0, 100.0);
            if (Health <= 0.0)
            {
                IsAlive = false;
                DeathReason = Enums.DeathReason.Starvation;
                DiedAt = now;
                _domainEvents.Add(new CatDiedDomainEvent(Id, DeathReason.Value, now));
            }
        }
    }

    public void ApplyHappinessDecay(TimeSpan deltaTime, DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        var happinessRate = Math.Max(0.1, Coefficients.Happiness);
        var happinessDelta = (deltaTime.TotalMinutes * 1.5) / happinessRate;
        Happiness = Math.Clamp(Happiness - happinessDelta, 0.0, 100.0);

        if (Happiness <= 0.0)
        {
            var healthDelta = deltaTime.TotalMinutes * 5.0;
            Health = Math.Clamp(Health - healthDelta, 0.0, 100.0);
            if (Health <= 0.0)
            {
                IsAlive = false;
                DeathReason = Enums.DeathReason.Depression;
                DiedAt = now;
                _domainEvents.Add(new CatDiedDomainEvent(Id, DeathReason.Value, now));
            }
        }
    }

    public void ApplyEffect(double deltaHealth, double deltaHunger, double deltaHappiness, string reason, DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        Health = Math.Clamp(Health + deltaHealth, 0.0, 100.0);
        Hunger = Math.Clamp(Hunger + deltaHunger, 0.0, 100.0);
        Happiness = Math.Clamp(Happiness + deltaHappiness, 0.0, 100.0);
        LastUpdatedAt = now;

        if (Health <= 0.0)
        {
            IsAlive = false;
            DeathReason = reason.Contains("Depression", StringComparison.OrdinalIgnoreCase)
                ? Enums.DeathReason.Depression
                : (reason.Contains("Starvation", StringComparison.OrdinalIgnoreCase)
                    ? Enums.DeathReason.Starvation
                    : Enums.DeathReason.Injuries);
            DiedAt = now;
            _domainEvents.Add(new CatDiedDomainEvent(Id, DeathReason.Value, now));
        }
        else
        {
            _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
        }
    }

    public void Tick(TimeSpan deltaTime, DateTimeOffset now)
    {
        if (!IsAlive)
        {
            return;
        }

        var initialHealth = Health;
        var initialHunger = Hunger;
        var initialHappiness = Happiness;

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

        LastUpdatedAt = now;

        if (Math.Abs(Health - initialHealth) > 0.001 ||
            Math.Abs(Hunger - initialHunger) > 0.001 ||
            Math.Abs(Happiness - initialHappiness) > 0.001)
        {
            _domainEvents.Add(new CatVitalsUpdatedDomainEvent(Id, Health, Hunger, Happiness, now));
        }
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

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
