using System.Diagnostics;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxProcessorBackgroundService : BackgroundService
{
    private static readonly ActivitySource OutboxSource = new("CatCafe.Server");
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessorBackgroundService> _logger;
    public const int MaxRetryAttempts = 5;

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessorBackgroundService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IRabbitMqPublisher>();

                var processedCount = await ProcessBatchAsync(dbContext, publisher, stoppingToken);
                if (processedCount == 0)
                {
                    await Task.Delay(500, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing outbox messages.");
                await Task.Delay(2000, stoppingToken);
            }
        }

        _logger.LogInformation("OutboxProcessorBackgroundService stopped.");
    }

    public async Task<int> ProcessBatchAsync(
        CatCafeDbContext dbContext,
        IRabbitMqPublisher publisher,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        string batchStatus = "success";
        int processedCount = 0;

        try
        {
            List<OutboxMessage> messages;
            IDbContextTransaction? transaction = null;

            if (dbContext.Database.IsNpgsql())
            {
                transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                messages = await dbContext.OutboxMessages
                    .FromSqlRaw(@"
                        SELECT * FROM ""outbox_messages""
                        WHERE ""processed_on_utc"" IS NULL AND ""is_dead_letter"" = FALSE
                        ORDER BY ""occurred_on_utc""
                        LIMIT 20
                        FOR UPDATE SKIP LOCKED")
                    .ToListAsync(cancellationToken);
            }
            else
            {
                messages = await dbContext.OutboxMessages
                    .Where(m => m.ProcessedOnUtc == null && !m.IsDeadLetter)
                    .OrderBy(m => m.OccurredOnUtc)
                    .Take(20)
                    .ToListAsync(cancellationToken);
            }

            if (messages.Count > 0)
            {
                foreach (var message in messages)
                {
                    ActivityLink[] links = !string.IsNullOrEmpty(message.TraceParent) && ActivityContext.TryParse(message.TraceParent, message.TraceState, out var parentContext)
                        ? [new ActivityLink(parentContext)]
                        : [];

                    using var activity = OutboxSource.StartActivity(
                        $"Outbox.Publish {message.Type}",
                        ActivityKind.Producer,
                        default(ActivityContext),
                        links: links);

                    if (activity != null)
                    {
                        activity.SetTag("messaging.system", "rabbitmq");
                        activity.SetTag("messaging.destination", message.Type);
                        activity.SetTag("outbox.message_id", message.Id.ToString());
                        if (!string.IsNullOrEmpty(message.CorrelationId))
                        {
                            activity.SetTag("correlation_id", message.CorrelationId);
                        }
                    }

                    try
                    {
                        await publisher.PublishAsync(
                            message.Type,
                            message.Content,
                            message.TraceParent,
                            message.TraceState,
                            message.CorrelationId,
                            cancellationToken);

                        message.ProcessedOnUtc = DateTimeOffset.UtcNow;
                        message.Error = null;
                    }
                    catch (Exception ex)
                    {
                        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                        message.RetryCount++;
                        message.Error = ex.Message;
                        if (message.RetryCount >= MaxRetryAttempts)
                        {
                            message.IsDeadLetter = true;
                            _logger.LogError(ex, "Failed to publish outbox message {MessageId} of type {MessageType}. Max retries reached ({MaxRetries}), marked as dead-letter.", message.Id, message.Type, MaxRetryAttempts);
                        }
                        else
                        {
                            _logger.LogWarning(ex, "Failed to publish outbox message {MessageId} of type {MessageType}. Retry {RetryCount}/{MaxRetries}.", message.Id, message.Type, message.RetryCount, MaxRetryAttempts);
                        }
                    }
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                if (transaction != null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            else
            {
                if (transaction != null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }

            processedCount = messages.Count;
            return processedCount;
        }
        catch (Exception)
        {
            batchStatus = "error";
            throw;
        }
        finally
        {
            stopwatch.Stop();
            CatCafeMetrics.BackgroundTaskDurationSeconds
                .WithLabels("outbox_batch", batchStatus)
                .Observe(stopwatch.Elapsed.TotalSeconds);

            var pendingReady = await dbContext.OutboxMessages.CountAsync(m => m.ProcessedOnUtc == null && !m.IsDeadLetter, cancellationToken);
            var pendingDeadLetter = await dbContext.OutboxMessages.CountAsync(m => m.IsDeadLetter, cancellationToken);

            CatCafeMetrics.OutboxMessagesPending.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.OutboxMessagesPending.WithLabels("dead_letter").Set(pendingDeadLetter);

            CatCafeMetrics.TasksPending.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.TasksPending.WithLabels("dead_letter").Set(pendingDeadLetter);

            CatCafeMetrics.TasksPendingTotal.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.TasksPendingTotal.WithLabels("dead_letter").Set(pendingDeadLetter);
        }
    }
}
