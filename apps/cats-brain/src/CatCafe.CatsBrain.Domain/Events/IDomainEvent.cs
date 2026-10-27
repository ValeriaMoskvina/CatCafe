namespace CatCafe.CatsBrain.Domain.Events;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
