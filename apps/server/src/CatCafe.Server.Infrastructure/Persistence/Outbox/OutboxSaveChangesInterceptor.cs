using System.Diagnostics;
using System.Text.Json;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Domain.Cats.Events;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Infrastructure.Persistence.Audit;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

        var aggregateEntries = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .ToList();

        if (aggregateEntries.Count > 0)
        {
            var now = DateTimeOffset.UtcNow;
            var currentActivity = Activity.Current;
            var traceParent = currentActivity?.Id;
            var traceState = currentActivity?.TraceStateString;
            var traceId = currentActivity?.TraceId.ToHexString();
            var correlationId = currentActivity?.GetBaggageItem("correlation_id") ?? CorrelationContext.Current;

            var outboxMessages = new List<OutboxMessage>();
            var eventLogs = new List<CatCafeEventLog>();

            foreach (var entry in aggregateEntries)
            {
                Guid? aggregateId = entry.Entity is IEntity<Guid> guidEntity ? guidEntity.Id : null;

                foreach (var domainEvent in entry.Entity.DomainEvents)
                {
                    var serialized = JsonSerializer.Serialize((object)domainEvent);
                    var eventType = domainEvent.GetType().Name;

                    if (domainEvent is IIntegrationOutboxEvent)
                    {
                        outboxMessages.Add(new OutboxMessage
                        {
                            Id = Guid.NewGuid(),
                            Type = eventType,
                            Content = serialized,
                            OccurredOnUtc = now,
                            Status = OutboxStatus.Pending,
                            Attempts = 0,
                            LastUpdatedUtc = now,
                            LeasedBy = null,
                            LeaseExpiresAtUtc = null,
                            TraceParent = traceParent,
                            TraceState = traceState,
                            CorrelationId = correlationId
                        });
                    }

                    if (domainEvent is not CatMovementUpdatedDomainEvent)
                    {
                        eventLogs.Add(new CatCafeEventLog
                        {
                            Id = Guid.NewGuid(),
                            AggregateId = aggregateId,
                            EventType = eventType,
                            Payload = serialized,
                            TraceId = traceId,
                            CorrelationId = correlationId,
                            OccurredOnUtc = now
                        });
                    }
                }

                entry.Entity.ClearDomainEvents();
            }

            if (outboxMessages.Count > 0)
            {
                context.Set<OutboxMessage>().AddRange(outboxMessages);
            }

            if (eventLogs.Count > 0)
            {
                context.Set<CatCafeEventLog>().AddRange(eventLogs);
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
