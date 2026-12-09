using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.Errors;
using CatCafe.Server.Domain.Cats.Events;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;

namespace CatCafe.Server.Domain.Cats;

public class Cat : AggregateRoot<Guid>
{
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset Birthday { get; private set; }
    public Gender Gender { get; private set; }
    public CoatColor Color { get; private set; }
    public CatBreed Breed { get; private set; }
    public CatCharacter Character { get; private set; } = null!;
    public CatCoefficients Coefficients { get; private set; } = null!;

    public CatStateSnapshot State { get; private set; } = null!;
    public CatMovement Movement { get; private set; } = null!;

    public Position CurrentPosition => Movement.StartPosition;
    public CatActionType CurrentAction => Movement.Action;
    public long MovementVersion => Movement.MovementVersion;

    public static readonly TimeSpan InteractionCooldownDuration = TimeSpan.FromSeconds(3);
    public DateTimeOffset? LastInteractedAtUtc { get; private set; }
    public DateTimeOffset? LastStateUpdatedAtUtc { get; private set; }

    public bool IsAlive => State != null && State.Health > 0 && (State.DeathTime == default || State.DeathTime > DateTimeOffset.UtcNow);

    protected Cat() : base(default) { }

    public Cat(
        Guid id,
        Guid ownerId,
        string name,
        Gender gender,
        CoatColor color,
        CatBreed breed,
        CatCharacter character,
        CatCoefficients coefficients,
        DateTimeOffset birthday,
        CatStateSnapshot initialState,
        Position initialPosition) : base(id)
    {
        OwnerId = ownerId != Guid.Empty ? ownerId : throw new ArgumentException("Owner ID cannot be empty.", nameof(ownerId));
        Name = !string.IsNullOrWhiteSpace(name) ? name : throw new ArgumentException("Cat name cannot be empty.", nameof(name));
        Gender = gender;
        Color = color;
        Breed = breed;
        Character = character ?? throw new ArgumentNullException(nameof(character));
        Coefficients = coefficients ?? CatCoefficients.Default();
        Birthday = birthday;
        State = initialState ?? throw new ArgumentNullException(nameof(initialState));
        Movement = CatMovement.Stationary(initialPosition, CatActionType.Stand);

        AddDomainEvent(new CatCreatedDomainEvent(
            Id,
            OwnerId,
            Name,
            Gender,
            Breed,
            Color,
            Character,
            Coefficients,
            initialPosition,
            DateTimeOffset.UtcNow));
    }

    public Result CanInteract(Guid userId, DateTimeOffset? utcNow = null)
    {
        if (OwnerId != userId)
        {
            return Result.Failure(CatErrors.NotOwner);
        }

        if (!IsAlive)
        {
            return Result.Failure(CatErrors.AlreadyDead);
        }

        var now = utcNow ?? DateTimeOffset.UtcNow;
        if (LastInteractedAtUtc.HasValue && now - LastInteractedAtUtc.Value < InteractionCooldownDuration)
        {
            return Result.Failure(CatErrors.InteractionCooldown);
        }

        return Result.Success();
    }

    public Result Feed(Guid userId, DateTimeOffset? utcNow = null)
    {
        var canInteractResult = CanInteract(userId, utcNow);
        if (canInteractResult.IsFailure)
        {
            return canInteractResult;
        }

        if (State.Hunger < 10)
        {
            return Result.Failure(CatErrors.AlreadyFed);
        }

        var now = utcNow ?? DateTimeOffset.UtcNow;
        LastInteractedAtUtc = now;

        var hungerReduction = (int)Math.Round(30.0 * Math.Max(0.5, Coefficients.Satiety));
        var newHunger = Math.Max(0, State.Hunger - hungerReduction);
        var bonusHappiness = (int)Math.Round(10.0 * Math.Max(0.5, Coefficients.Happiness));
        var newHappiness = Math.Min(100, State.Happiness + bonusHappiness);

        State = new CatStateSnapshot(State.Health, newHunger, newHappiness, State.DeathTime);

        AddDomainEvent(new CatFedDomainEvent(Id, userId, now));
        return Result.Success();
    }

    public Result Pet(Guid userId, DateTimeOffset? utcNow = null)
    {
        var canInteractResult = CanInteract(userId, utcNow);
        if (canInteractResult.IsFailure)
        {
            return canInteractResult;
        }

        var now = utcNow ?? DateTimeOffset.UtcNow;
        LastInteractedAtUtc = now;

        var bonusHappiness = (int)(15 * Coefficients.Tactility);
        var newHappiness = Math.Min(100, State.Happiness + bonusHappiness);

        State = new CatStateSnapshot(State.Health, State.Hunger, newHappiness, State.DeathTime);

        AddDomainEvent(new CatPettedDomainEvent(Id, userId, now));
        return Result.Success();
    }

    public bool IsStateUpdateStale(DateTimeOffset occurredOn)
    {
        return LastStateUpdatedAtUtc.HasValue && occurredOn < LastStateUpdatedAtUtc.Value;
    }

    public void UpdateState(CatStateSnapshot newState, DateTimeOffset? occurredOn = null)
    {
        State = newState ?? throw new ArgumentNullException(nameof(newState));

        if (occurredOn.HasValue)
        {
            LastStateUpdatedAtUtc = occurredOn.Value;
        }

        if (!IsAlive)
        {
            AddDomainEvent(new CatDiedDomainEvent(Id, newState.DeathTime, DateTimeOffset.UtcNow));
        }
        else
        {
            AddDomainEvent(new CatStateUpdatedDomainEvent(Id, newState, DateTimeOffset.UtcNow));
        }
    }

    public void UpdateMovement(CatMovement newMovement)
    {
        if (newMovement == null) throw new ArgumentNullException(nameof(newMovement));

        if (newMovement.MovementVersion <= Movement.MovementVersion)
        {
            return;
        }

        Movement = newMovement;
        AddDomainEvent(new CatMovementUpdatedDomainEvent(Id, newMovement, DateTimeOffset.UtcNow));
    }

    public void UpdateMovement(Position position, CatActionType action, long movementVersion)
    {
        if (movementVersion <= Movement.MovementVersion)
        {
            return;
        }

        Movement = new CatMovement(movementVersion, action, position, position, 0f, DateTimeOffset.UtcNow);
        AddDomainEvent(new CatMovementUpdatedDomainEvent(Id, Movement, DateTimeOffset.UtcNow));
    }

    public void StartAction(CatActionType action, Guid? targetCatId = null)
    {
        if (!IsAlive) return;

        Movement = Movement with { Action = action };
        AddDomainEvent(new CatActionStartedDomainEvent(Id, action, targetCatId, DateTimeOffset.UtcNow));
    }

    public void MarkDead(DateTimeOffset deathTime)
    {
        var currentHunger = State?.Hunger ?? 0;
        var currentHappiness = State?.Happiness ?? 0;
        State = new CatStateSnapshot(0, currentHunger, currentHappiness, deathTime);
        AddDomainEvent(new CatDiedDomainEvent(Id, deathTime, DateTimeOffset.UtcNow));
    }
}
