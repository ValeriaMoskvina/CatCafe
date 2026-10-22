using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;

namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Доменное событие: кот предложил рандеву другому коту (для драки или ласки).
/// </summary>
public sealed record CatRendezvousProposedDomainEvent(
    Guid InitiatorCatId,
    Guid TargetCatId,
    Position MeetingPoint,
    CatActionType EngagementType,
    DateTimeOffset ProposedAt
) : IDomainEvent
{
    public DateTimeOffset OccurredAt => ProposedAt;
}
