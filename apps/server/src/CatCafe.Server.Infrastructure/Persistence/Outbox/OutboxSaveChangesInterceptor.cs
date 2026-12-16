using System.Diagnostics;
using System.Text.Json;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Domain.Common;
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

        var domainEvents = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .SelectMany(x => x.Entity.DomainEvents)
            .ToList();

        if (domainEvents.Count > 0)
        {
            var now = DateTimeOffset.UtcNow;
            var currentActivity = Activity.Current;
            var traceParent = currentActivity?.Id;
            var traceState = currentActivity?.TraceStateString;
            var correlationId = currentActivity?.GetBaggageItem("correlation_id")
                ?? CorrelationContext.Current;

            var outboxMessages = domainEvents.Select(e => new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = e.GetType().Name,
                Content = JsonSerializer.Serialize((object)e),
                OccurredOnUtc = now,
                Status = OutboxStatus.Pending,
                Attempts = 0,
                LastUpdatedUtc = now,
                LeasedBy = null,
                LeaseExpiresAtUtc = null,
                TraceParent = traceParent,
                TraceState = traceState,
                CorrelationId = correlationId
            }).ToList();

            context.Set<OutboxMessage>().AddRange(outboxMessages);

            foreach (var entry in context.ChangeTracker.Entries<IAggregateRoot>())
            {
                entry.Entity.ClearDomainEvents();
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
