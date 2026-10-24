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
    
    public CatStateSnapshot State { get; private set; } = null!;
    public Position CurrentPosition { get; private set; }
    public CatActionType CurrentAction { get; private set; }
    public long MovementVersion { get; private set; }

    public bool IsAlive => State != null && State.Health > 0 && (State.DeathTime == default || State.DeathTime > DateTimeOffset.UtcNow);

    private Cat() : base(Guid.Empty)
    {
    }

    public Cat(
        Guid id,
        Guid ownerId,
        string name,
        Gender gender,
        CoatColor color,
        CatBreed breed,
        CatCharacter character,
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
        Birthday = birthday;
        State = initialState ?? throw new ArgumentNullException(nameof(initialState));
        CurrentPosition = initialPosition;
        CurrentAction = CatActionType.Stand;

        AddDomainEvent(new CatCreatedDomainEvent(Id, OwnerId, Name, Gender, Breed, Color, Character, DateTimeOffset.UtcNow));
    }

    public Result CanInteract(Guid userId)
    {
        if (OwnerId != userId)
        {
            return Result.Failure(CatErrors.NotOwner);
        }

        if (!IsAlive)
        {
            return Result.Failure(CatErrors.AlreadyDead);
        }

        return Result.Success();
    }

    public Result Feed(Guid userId)
    {
        var canInteractResult = CanInteract(userId);
        if (canInteractResult.IsFailure)
        {
            return canInteractResult;
        }

        AddDomainEvent(new CatFedDomainEvent(Id, userId, DateTimeOffset.UtcNow));
        return Result.Success();
    }

    public Result Pet(Guid userId)
    {
        var canInteractResult = CanInteract(userId);
        if (canInteractResult.IsFailure)
        {
            return canInteractResult;
        }

        AddDomainEvent(new CatPettedDomainEvent(Id, userId, DateTimeOffset.UtcNow));
        return Result.Success();
    }

    public void UpdateState(CatStateSnapshot newState)
    {
        State = newState ?? throw new ArgumentNullException(nameof(newState));
        AddDomainEvent(new CatStateUpdatedDomainEvent(Id, newState, DateTimeOffset.UtcNow));

        if (!IsAlive)
        {
            AddDomainEvent(new CatDiedDomainEvent(Id, newState.DeathTime, DateTimeOffset.UtcNow));
        }
    }

    public void UpdatePosition(Position position, CatActionType action)
    {
        CurrentPosition = position;
        CurrentAction = action;
    }

    public void UpdateMovement(Position position, CatActionType action, long movementVersion)
    {
        CurrentPosition = position;
        CurrentAction = action;
        MovementVersion = movementVersion;
    }

    public void MarkDead(DateTimeOffset deathTime)
    {
        var currentSatiety = State?.Satiety ?? 0;
        var currentHappiness = State?.Happiness ?? 0;
        var currentEnergy = State?.Energy ?? 0;
        State = new CatStateSnapshot(currentSatiety, currentHappiness, 0, currentEnergy, deathTime);
        AddDomainEvent(new CatDiedDomainEvent(Id, deathTime, DateTimeOffset.UtcNow));
    }
}
