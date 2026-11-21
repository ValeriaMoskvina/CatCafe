using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

public class CatAgent
{
    private readonly List<IDomainEvent> _domainEvents = [];

    private CatAgent()
    {
    }

    public Guid Id { get; private set; }
    public CatCharacter Character { get; private set; }
    public CatCoefficients Coefficients { get; private set; }
    public CatMovement Movement { get; private set; }
    public CatActionType CurrentAction { get; private set; }
    public Guid CurrentActionId { get; private set; } = Guid.NewGuid();
    public RendezvousState RendezvousState { get; private set; }
    public Guid? EngagedWithCatId { get; private set; }
    public Position? RendezvousPoint { get; private set; }
    public DateTimeOffset ActionStartedAt { get; private set; }
    public DateTimeOffset? ActionExpiresAt { get; private set; }
    public DateTimeOffset? EncounterCooldownUntil { get; private set; }
    public long MovementVersion { get; private set; } = 1;

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public bool CanEncounter(DateTimeOffset now) => !EncounterCooldownUntil.HasValue || now >= EncounterCooldownUntil.Value;

    public static CatAgent Create(
        Guid id,
        CatCharacter character,
        CatCoefficients coefficients,
        Position? initialPosition = null,
        DateTimeOffset? now = null,
        long? initialMovementVersion = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Cat ID cannot be empty.", nameof(id));
        }

        if (!Enum.IsDefined(typeof(CatCharacter), character))
        {
            throw new ArgumentOutOfRangeException(nameof(character), "Invalid cat character.");
        }

        var currentTime = now ?? DateTimeOffset.UtcNow;
        var spawnPosition = initialPosition ?? Position.DefaultStart;
        var version = initialMovementVersion ?? 1;

        var agent = new CatAgent
        {
            Id = id,
            Character = character,
            Coefficients = coefficients,
            MovementVersion = version,
            CurrentAction = CatActionType.Stand,
            RendezvousState = RendezvousState.None,
            EngagedWithCatId = null,
            RendezvousPoint = null,
            ActionStartedAt = currentTime,
            ActionExpiresAt = null,
            Movement = CatMovement.Standing(spawnPosition, currentTime, version)
        };

        return agent;
    }

    public static (CatActionType Action, TimeSpan Duration) ResolveEncounter(CatCharacter first, CatCharacter second, Random? random = null)
    {
        var rng = random ?? Random.Shared;

        if (first == CatCharacter.Aggressive || second == CatCharacter.Aggressive)
        {
            var fightDuration = 3.0 + rng.NextDouble() * (5.0 - 3.0);
            return (CatActionType.Fight, TimeSpan.FromSeconds(fightDuration));
        }

        var lickDuration = 4.0 + rng.NextDouble() * (6.0 - 4.0);
        return (CatActionType.Lick, TimeSpan.FromSeconds(lickDuration));
    }

    public (CatActionType Action, TimeSpan Duration) DetermineEncounterWith(CatAgent other, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(other);
        return ResolveEncounter(Character, other.Character, random);
    }

    public void StartWalking(Position targetPosition, double speed, DateTimeOffset now)
    {
        if (speed <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be greater than zero.");
        }

        var currentPos = Movement.CalculateCurrentPosition(now);
        var distance = currentPos.DistanceTo(targetPosition);
        var durationSeconds = distance / speed;
        var arrivalTime = now.AddSeconds(durationSeconds);

        MovementVersion++;
        Movement = new CatMovement(currentPos, targetPosition, speed, now, MovementVersion);

        var previousAction = CurrentAction;
        CurrentAction = CatActionType.Walk;
        ActionStartedAt = now;
        ActionExpiresAt = arrivalTime;

        _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));

        if (previousAction != CatActionType.Walk)
        {
            CurrentActionId = Guid.NewGuid();

            if (previousAction != CatActionType.Stand)
            {
                _domainEvents.Add(new CatActionEndedDomainEvent(Id, previousAction, now));
            }

            _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Walk, null, durationSeconds, now, CurrentActionId));
        }
    }

    public void Stop(DateTimeOffset now)
    {
        var currentPos = Movement.CalculateCurrentPosition(now);

        if (Movement.Speed > 0.0001)
        {
            MovementVersion++;
            Movement = CatMovement.Standing(currentPos, now, MovementVersion);
            _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
        }

        if (CurrentAction == CatActionType.Walk)
        {
            CurrentActionId = Guid.NewGuid();
            CurrentAction = CatActionType.Stand;
            ActionStartedAt = now;
            var standDuration = CalculateStandDuration();
            ActionExpiresAt = now + standDuration;

            _domainEvents.Add(new CatActionEndedDomainEvent(Id, CatActionType.Walk, now));
            _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Stand, null, standDuration.TotalSeconds, now, CurrentActionId));
        }
    }

    public void Pet(DateTimeOffset now, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        if (RendezvousState == RendezvousState.InEngagement)
        {
            return;
        }

        if (Movement.Speed > 0.0001)
        {
            var currentPos = Movement.CalculateCurrentPosition(now);
            MovementVersion++;
            Movement = CatMovement.Standing(currentPos, now, MovementVersion);
            _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
        }

        var previousAction = CurrentAction;
        if (previousAction != CatActionType.Pet)
        {
            if (previousAction != CatActionType.Stand)
            {
                _domainEvents.Add(new CatActionEndedDomainEvent(Id, previousAction, now));
            }

            CurrentActionId = Guid.NewGuid();
            CurrentAction = CatActionType.Pet;
            ActionStartedAt = now;
            ActionExpiresAt = now + duration;

            _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Pet, null, duration.TotalSeconds, now, CurrentActionId));

            var happinessDelta = 15.0 * Math.Max(0.5, Coefficients.Tactility);
            _domainEvents.Add(new CatVitalsEffectDomainEvent(Id, "PlayerPet", 0.0, 0.0, happinessDelta, now, CurrentActionId));
        }
        else
        {
            ActionExpiresAt = now + duration;
        }
    }

    public void Feed(DateTimeOffset now, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        if (RendezvousState == RendezvousState.InEngagement)
        {
            return;
        }

        if (Movement.Speed > 0.0001)
        {
            var currentPos = Movement.CalculateCurrentPosition(now);
            MovementVersion++;
            Movement = CatMovement.Standing(currentPos, now, MovementVersion);
            _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
        }

        var previousAction = CurrentAction;
        if (previousAction != CatActionType.Eat)
        {
            if (previousAction != CatActionType.Stand)
            {
                _domainEvents.Add(new CatActionEndedDomainEvent(Id, previousAction, now));
            }

            CurrentActionId = Guid.NewGuid();
            CurrentAction = CatActionType.Eat;
            ActionStartedAt = now;
            ActionExpiresAt = now + duration;

            _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Eat, null, duration.TotalSeconds, now, CurrentActionId));

            var hungerDelta = -30.0 * Math.Max(0.5, Coefficients.Satiety);
            var happinessDelta = 10.0 * Math.Max(0.5, Coefficients.Happiness);
            _domainEvents.Add(new CatVitalsEffectDomainEvent(Id, "EatingFood", 0.0, hungerDelta, happinessDelta, now, CurrentActionId));
        }
        else
        {
            ActionExpiresAt = now + duration;
        }
    }

    public void ProposeRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        if (partnerId == Guid.Empty || partnerId == Id)
        {
            throw new ArgumentException("Invalid partner ID.", nameof(partnerId));
        }

        RendezvousState = RendezvousState.MovingToMeetingPoint;
        EngagedWithCatId = partnerId;
        RendezvousPoint = meetingPoint;

        StartWalking(meetingPoint, speed, now);
    }

    public void AcceptRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        if (partnerId == Guid.Empty || partnerId == Id)
        {
            throw new ArgumentException("Invalid partner ID.", nameof(partnerId));
        }

        RendezvousState = RendezvousState.MovingToMeetingPoint;
        EngagedWithCatId = partnerId;
        RendezvousPoint = meetingPoint;

        StartWalking(meetingPoint, speed, now);
    }

    public void StartEngagement(
        CatActionType engagementType,
        DateTimeOffset now,
        TimeSpan duration,
        Guid? partnerId = null,
        Random? random = null,
        CombatDamageSettings damageSettings = default)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be greater than zero.");
        }

        if (engagementType != CatActionType.Fight && engagementType != CatActionType.Lick)
        {
            throw new ArgumentException("Engagement type must be either Fight or Lick.", nameof(engagementType));
        }

        if (partnerId.HasValue && partnerId.Value != Guid.Empty)
        {
            EngagedWithCatId = partnerId.Value;
        }

        if (Movement.Speed > 0.0001)
        {
            var currentPos = Movement.CalculateCurrentPosition(now);
            MovementVersion++;
            Movement = CatMovement.Standing(currentPos, now, MovementVersion);
            _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
        }

        var previousAction = CurrentAction;
        if (previousAction != engagementType)
        {
            if (previousAction != CatActionType.Stand)
            {
                _domainEvents.Add(new CatActionEndedDomainEvent(Id, previousAction, now));
            }

            CurrentActionId = Guid.NewGuid();
            RendezvousState = RendezvousState.InEngagement;
            CurrentAction = engagementType;
            ActionStartedAt = now;
            ActionExpiresAt = now + duration;
            EncounterCooldownUntil = ActionExpiresAt.Value + TimeSpan.FromSeconds(10.0);

            _domainEvents.Add(new CatActionStartedDomainEvent(Id, engagementType, EngagedWithCatId, duration.TotalSeconds, now, CurrentActionId));

            switch (engagementType)
            {
                case CatActionType.Fight:
                    var healthDamage = damageSettings.CalculateDamage(random);
                    _domainEvents.Add(new CatVitalsEffectDomainEvent(Id, "FightDamage", -healthDamage, 5.0, -10.0, now, CurrentActionId));
                    break;
                case CatActionType.Lick:
                {
                    var happinessBonus = 10.0 * Math.Max(0.5, Coefficients.Tactility);
                    _domainEvents.Add(new CatVitalsEffectDomainEvent(Id, "LickingBoost", 0.0, 0.0, happinessBonus, now, CurrentActionId));
                    break;
                }
            }
        }
        else
        {
            ActionExpiresAt = now + duration;
        }
    }

    public void CompleteEngagement(DateTimeOffset now)
    {
        if (RendezvousState != RendezvousState.InEngagement)
        {
            return;
        }

        var endedAction = CurrentAction;
        _domainEvents.Add(new CatActionEndedDomainEvent(Id, endedAction, now));

        RendezvousState = RendezvousState.None;
        EngagedWithCatId = null;
        RendezvousPoint = null;

        CurrentActionId = Guid.NewGuid();
        CurrentAction = CatActionType.Stand;
        ActionStartedAt = now;
        var standDuration = CalculateStandDuration();
        ActionExpiresAt = now + standDuration;
        EncounterCooldownUntil = ActionExpiresAt.Value + TimeSpan.FromSeconds(10.0);

        MovementVersion++;
        Movement = CatMovement.Standing(Movement.CalculateCurrentPosition(now), now, MovementVersion);
        _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));

        _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Stand, null, standDuration.TotalSeconds, now, CurrentActionId));
    }

    public void CancelEngagement(DateTimeOffset now)
    {
        if (RendezvousState == RendezvousState.None)
        {
            return;
        }

        if (CurrentAction == CatActionType.Fight || CurrentAction == CatActionType.Lick)
        {
            _domainEvents.Add(new CatActionEndedDomainEvent(Id, CurrentAction, now));
        }

        RendezvousState = RendezvousState.None;
        EngagedWithCatId = null;
        RendezvousPoint = null;

        CurrentActionId = Guid.NewGuid();
        CurrentAction = CatActionType.Stand;
        ActionStartedAt = now;
        var standDuration = CalculateStandDuration();
        ActionExpiresAt = now + standDuration;
        EncounterCooldownUntil = ActionExpiresAt.Value + TimeSpan.FromSeconds(10.0);

        _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Stand, null, standDuration.TotalSeconds, now, CurrentActionId));

        if (Movement.Speed > 0.0001)
        {
            var currentPos = Movement.CalculateCurrentPosition(now);
            MovementVersion++;
            Movement = CatMovement.Standing(currentPos, now, MovementVersion);
            _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
        }
    }

    public void Tick(DateTimeOffset now)
    {
        Tick(now, RoomBounds.Default, 1.0);
    }

    public void Tick(DateTimeOffset now, RoomBounds bounds, double speedMultiplier = 1.0)
    {
        if (CurrentAction == CatActionType.Walk)
        {
            if (Movement.HasReachedTarget(now) || (ActionExpiresAt.HasValue && now >= ActionExpiresAt.Value))
            {
                var arrivalPos = Movement.TargetPosition;
                MovementVersion++;
                Movement = CatMovement.Standing(arrivalPos, now, MovementVersion);
                CurrentActionId = Guid.NewGuid();
                CurrentAction = CatActionType.Stand;
                ActionStartedAt = now;
                var standDuration = CalculateStandDuration();
                ActionExpiresAt = now + standDuration;

                _domainEvents.Add(new CatMovementUpdatedDomainEvent(Id, Movement));
                _domainEvents.Add(new CatActionEndedDomainEvent(Id, CatActionType.Walk, now));
                _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Stand, null, standDuration.TotalSeconds, now, CurrentActionId));
            }
        }
        else if (CurrentAction == CatActionType.Stand)
        {
            if (RendezvousState != RendezvousState.None && !EngagedWithCatId.HasValue)
            {
                RendezvousState = RendezvousState.None;
            }

            if (RendezvousState == RendezvousState.None && (!ActionExpiresAt.HasValue || now >= ActionExpiresAt.Value))
            {
                StartWalkingToRandomTarget(bounds, now, speedMultiplier: speedMultiplier);
            }
        }
        else if (CurrentAction == CatActionType.Pet || CurrentAction == CatActionType.Eat)
        {
            if (ActionExpiresAt.HasValue && now >= ActionExpiresAt.Value)
            {
                var finishedAction = CurrentAction;
                CurrentActionId = Guid.NewGuid();
                CurrentAction = CatActionType.Stand;
                ActionStartedAt = now;
                var standDuration = CalculateStandDuration();
                ActionExpiresAt = now + standDuration;

                _domainEvents.Add(new CatActionEndedDomainEvent(Id, finishedAction, now));
                _domainEvents.Add(new CatActionStartedDomainEvent(Id, CatActionType.Stand, null, standDuration.TotalSeconds, now, CurrentActionId));
            }
        }
        else if (CurrentAction == CatActionType.Fight || CurrentAction == CatActionType.Lick)
        {
            if (ActionExpiresAt.HasValue && now >= ActionExpiresAt.Value)
            {
                CompleteEngagement(now);
            }
        }
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private void StartWalkingToRandomTarget(RoomBounds bounds, DateTimeOffset now, Random? random = null, double speedMultiplier = 1.0)
    {
        var rng = random ?? Random.Shared;
        var currentPos = Movement.CalculateCurrentPosition(now);
        Position target;
        var attempts = 0;

        do
        {
            var targetX = bounds.MinX + rng.NextDouble() * (bounds.MaxX - bounds.MinX);
            var targetY = bounds.MinY + rng.NextDouble() * (bounds.MaxY - bounds.MinY);
            target = new Position(targetX, targetY);
            attempts++;
        } while (attempts < 5 && target.DistanceTo(currentPos) < 2.0);

        var speed = CalculateSpeed(rng, speedMultiplier);
        StartWalking(target, speed, now);
    }

    private double CalculateSpeed(Random? random = null, double speedMultiplier = 1.0)
    {
        var rng = random ?? Random.Shared;
        var (min, max) = GetSpeedRange(Character);
        var baseSpeed = min + rng.NextDouble() * (max - min);
        var multiplier = speedMultiplier > 0.0 ? speedMultiplier : 1.0;
        return baseSpeed * multiplier;
    }

    private TimeSpan CalculateStandDuration(Random? random = null)
    {
        var rng = random ?? Random.Shared;
        var (min, max) = GetStandDurationRangeSeconds(Character);
        var seconds = min + rng.NextDouble() * (max - min);
        return TimeSpan.FromSeconds(seconds);
    }

    private static (double Min, double Max) GetSpeedRange(CatCharacter character) => character switch
    {
        CatCharacter.Aggressive => (2.5, 3.5),
        CatCharacter.Friendly => (1.2, 1.8),
        _ => (1.8, 2.2)
    };

    private static (double Min, double Max) GetStandDurationRangeSeconds(CatCharacter character) => character switch
    {
        CatCharacter.Aggressive => (3.0, 7.0),
        CatCharacter.Friendly => (10.0, 25.0),
        _ => (5.0, 15.0)
    };
}
