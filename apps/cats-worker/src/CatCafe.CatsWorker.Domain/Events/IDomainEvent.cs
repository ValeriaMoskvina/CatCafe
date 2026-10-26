namespace CatCafe.CatsWorker.Domain.Events;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
