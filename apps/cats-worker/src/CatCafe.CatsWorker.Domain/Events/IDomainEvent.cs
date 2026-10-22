namespace CatCafe.CatsWorker.Domain.Events;

/// <summary>
/// Маркерный интерфейс для событий доменного слоя Cat-Worker.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
