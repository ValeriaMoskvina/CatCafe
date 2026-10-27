using CatCafe.Contracts.Models;

namespace CatCafe.Contracts.Events;

public sealed record CatTrajectoryChangedIntegrationEvent(
    Guid EventId,
    Guid CatId,
    long MovementVersion,
    string Action,
    PositionDto StartPosition,
    PositionDto TargetPosition,
    float Speed,
    DateTimeOffset StartedAt,
    DateTimeOffset OccurredOn) : IIntegrationEvent;
