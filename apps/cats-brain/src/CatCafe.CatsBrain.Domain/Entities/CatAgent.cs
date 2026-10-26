using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.Events;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Entities;

public class CatAgent
{
    private readonly List<IDomainEvent> _domainEvents = [];
    public long MovementVersion { get; private set; } = 1;

    public Guid Id { get; private set; }
    public CatCharacter Character { get; private set; }
    public CatCoefficients Coefficients { get; private set; }
    public CatMovement Movement { get; private set; }
    public CatActionType CurrentAction { get; private set; }
    public RendezvousState RendezvousState { get; private set; }
    public Guid? EngagedWithCatId { get; private set; }
    public Position? RendezvousPoint { get; private set; }
    public DateTimeOffset ActionStartedAt { get; private set; }
    public DateTimeOffset? ActionExpiresAt { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected CatAgent()
    {
    }

    public static CatAgent Create(
        Guid id,
        CatCharacter character,
        CatCoefficients coefficients,
        Position? initialPosition = null,
        DateTimeOffset? now = null)
    {
        throw new NotImplementedException();
    }

    public void StartWalking(Position targetPosition, double speed, DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void Stop(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void ProposeRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void AcceptRendezvous(Guid partnerId, Position meetingPoint, CatActionType engagementType, double speed, DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void StartEngagement(CatActionType engagementType, DateTimeOffset now, TimeSpan duration)
    {
        throw new NotImplementedException();
    }

    public void CompleteEngagement(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void CancelEngagement(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void Pet(DateTimeOffset now, TimeSpan duration)
    {
        throw new NotImplementedException();
    }

    public void Feed(DateTimeOffset now, TimeSpan duration)
    {
        throw new NotImplementedException();
    }

    public void Tick(DateTimeOffset now)
    {
        throw new NotImplementedException();
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
