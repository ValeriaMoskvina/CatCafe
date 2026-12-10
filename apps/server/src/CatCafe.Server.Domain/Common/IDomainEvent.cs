namespace CatCafe.Server.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredOn { get; }
}

public interface IIntegrationOutboxEvent : IDomainEvent
{
}

