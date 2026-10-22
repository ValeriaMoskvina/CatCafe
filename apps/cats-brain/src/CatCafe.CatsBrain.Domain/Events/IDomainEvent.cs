namespace CatCafe.CatsBrain.Domain.Events;

/// <summary>
/// Маркерный интерфейс для событий доменного слоя.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
