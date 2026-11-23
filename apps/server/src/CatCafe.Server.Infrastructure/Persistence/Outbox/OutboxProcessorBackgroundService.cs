using System.Diagnostics;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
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

    public string WorkerId { get; }
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromSeconds(30);
    public int BatchSize { get; set; } = 20;

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger)
        : this(scopeFactory, logger, $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}")
    {
    }

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger,
        string workerId)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        WorkerId = workerId;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessorBackgroundService started for worker {WorkerId}.", WorkerId);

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
                _logger.LogError(ex, "An error occurred while processing outbox messages on worker {WorkerId}.", WorkerId);
                await Task.Delay(2000, stoppingToken);
            }
        }

        _logger.LogInformation("OutboxProcessorBackgroundService stopped for worker {WorkerId}.", WorkerId);
    }

    public async Task<int> ProcessBatchAsync(
        CatCafeDbContext dbContext,
        IRabbitMqPublisher publisher,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var batchStatus = "success";

        try
        {
            List<OutboxMessage> messages;
            var now = DateTimeOffset.UtcNow;
            var leaseExpiresAt = now.Add(LeaseDuration);

            if (dbContext.Database.IsNpgsql())
            {
                var pendingStatus = OutboxStatus.Pending.ToString();
                var processingStatus = OutboxStatus.Processing.ToString();
                var failedStatus = OutboxStatus.Failed.ToString();

                // Atomic claim: a single UPDATE ... FOR UPDATE SKIP LOCKED acquires the lease.
                messages = await dbContext.OutboxMessages
                    .FromSqlRaw(@"
                        UPDATE ""outbox_messages""
                        SET ""status"" = {0},
                            ""leased_by"" = {1},
                            ""lease_expires_at_utc"" = {2},
                            ""attempts"" = ""attempts"" + 1,
                            ""last_updated_utc"" = {3}
                        WHERE ""id"" IN (
                            SELECT ""id"" FROM ""outbox_messages""
                            WHERE ""status"" = {4}
                               OR (""status"" IN ({0}, {5}) AND ""lease_expires_at_utc"" < {3})
                            ORDER BY ""occurred_on_utc"" ASC
                            LIMIT {6}
                            FOR UPDATE SKIP LOCKED
                        )
                        RETURNING *",
                        processingStatus, WorkerId, leaseExpiresAt, now, pendingStatus, failedStatus, BatchSize)
                    .ToListAsync(cancellationToken);
            }
            else
            {
                messages = await dbContext.OutboxMessages
                    .Where(m => m.Status == OutboxStatus.Pending ||
                               ((m.Status == OutboxStatus.Processing || m.Status == OutboxStatus.Failed) && m.LeaseExpiresAtUtc < now))
                    .OrderBy(m => m.OccurredOnUtc)
                    .Take(BatchSize)
                    .ToListAsync(cancellationToken);

                if (messages.Count > 0)
                {
                    foreach (var message in messages)
                    {
                        message.Status = OutboxStatus.Processing;
                        message.LeasedBy = WorkerId;
                        message.LeaseExpiresAtUtc = leaseExpiresAt;
                        message.Attempts++;
                        message.LastUpdatedUtc = now;
                    }

                    await dbContext.SaveChangesAsync(cancellationToken);
                }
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
                        activity.SetTag("outbox.worker_id", WorkerId);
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

                        var completionTime = DateTimeOffset.UtcNow;
                        message.Status = OutboxStatus.Completed;
                        message.ProcessedOnUtc = completionTime;
                        message.LastUpdatedUtc = completionTime;
                        message.Error = null;
                        message.LeasedBy = null;
                        message.LeaseExpiresAtUtc = null;
                    }
                    catch (Exception ex)
                    {
                        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                        var failureTime = DateTimeOffset.UtcNow;
                        message.LastUpdatedUtc = failureTime;
                        message.Error = ex.Message;
                        message.LeasedBy = null;

                        if (message.Attempts >= MaxRetryAttempts)
                        {
                            message.Status = OutboxStatus.DeadLetter;
                            message.LeaseExpiresAtUtc = null;
                            _logger.LogError(ex, "Failed to publish outbox message {MessageId} of type {MessageType}. Max attempts reached ({MaxAttempts}), marked as dead-letter.", message.Id, message.Type, MaxRetryAttempts);
                        }
                        else
                        {
                            message.Status = OutboxStatus.Failed;
                            var backoffSeconds = Math.Pow(2, message.Attempts);
                            message.LeaseExpiresAtUtc = failureTime.AddSeconds(backoffSeconds);
                            _logger.LogWarning(ex, "Failed to publish outbox message {MessageId} of type {MessageType}. Attempt {Attempts}/{MaxAttempts}. Retry scheduled after {BackoffSeconds}s.", message.Id, message.Type, message.Attempts, MaxRetryAttempts, backoffSeconds);
                        }
                    }
                }

                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return messages.Count;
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

            var pendingReady = await dbContext.OutboxMessages.CountAsync(
                m => m.Status == OutboxStatus.Pending || m.Status == OutboxStatus.Processing || m.Status == OutboxStatus.Failed,
                cancellationToken);
            var pendingDeadLetter = await dbContext.OutboxMessages.CountAsync(
                m => m.Status == OutboxStatus.DeadLetter,
                cancellationToken);

            CatCafeMetrics.OutboxMessagesPending.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.OutboxMessagesPending.WithLabels("dead_letter").Set(pendingDeadLetter);

            CatCafeMetrics.TasksPending.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.TasksPending.WithLabels("dead_letter").Set(pendingDeadLetter);

            CatCafeMetrics.TasksPendingTotal.WithLabels("ready").Set(pendingReady);
            CatCafeMetrics.TasksPendingTotal.WithLabels("dead_letter").Set(pendingDeadLetter);
        }
    }
}
