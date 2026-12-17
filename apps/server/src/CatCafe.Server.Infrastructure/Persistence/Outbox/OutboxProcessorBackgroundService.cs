using System.Diagnostics;
using System.Net.Sockets;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Infrastructure.Configuration;
using CatCafe.Server.Infrastructure.Messaging;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client.Exceptions;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxProcessorBackgroundService : BackgroundService
{
    private static readonly ActivitySource OutboxSource = new("CatCafe.Server");
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessorBackgroundService> _logger;
    private readonly RabbitMqRetryOptions _retryOptions;
    private DateTimeOffset _lastMetricsRefreshUtc = DateTimeOffset.MinValue;
    public const int MaxRetryAttempts = 5;
    public static readonly TimeSpan MetricsRefreshInterval = TimeSpan.FromSeconds(5);

    public string WorkerId { get; }
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromSeconds(30);
    public int BatchSize { get; set; } = 20;

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger,
        IOptions<RabbitMqOptions>? options = null)
        : this(scopeFactory, logger, $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}", options)
    {
    }

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger,
        string workerId,
        IOptions<RabbitMqOptions>? options = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        WorkerId = workerId;
        _retryOptions = options?.Value?.Retry ?? new RabbitMqRetryOptions();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessorBackgroundService started for worker {WorkerId}.", WorkerId);

        int brokerFailureAttempt = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IRabbitMqPublisher>();

                var processedCount = await ProcessBatchAsync(dbContext, publisher, stoppingToken);

                if (brokerFailureAttempt > 0)
                {
                    _logger.LogInformation("Connection to RabbitMQ restored for Outbox processor.");
                    brokerFailureAttempt = 0;
                }

                if (processedCount == 0)
                {
                    await Task.Delay(500, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex) when (IsBrokerConnectionException(ex))
            {
                brokerFailureAttempt++;
                var delay = _retryOptions.GetDelay(brokerFailureAttempt);
                _logger.LogWarning(
                    "RabbitMQ is unavailable during outbox processing. Retry #{Attempt} with backoff delay {DelayMs:F0} ms.",
                    brokerFailureAttempt,
                    delay.TotalMilliseconds);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing outbox messages on worker {WorkerId}.", WorkerId);
                try
                {
                    await Task.Delay(2000, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("OutboxProcessorBackgroundService stopped for worker {WorkerId}.", WorkerId);
    }

    public static bool IsBrokerConnectionException(Exception? ex)
    {
        if (ex == null || ex is OperationCanceledException)
        {
            return false;
        }

        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is RabbitMqConnectionException ||
                current is BrokerUnreachableException ||
                current is ConnectFailureException ||
                current is SocketException ||
                current is TimeoutException)
            {
                return true;
            }

            if (current is AggregateException agg)
            {
                foreach (var inner in agg.InnerExceptions)
                {
                    if (IsBrokerConnectionException(inner))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public async Task<int> ProcessBatchAsync(
        CatCafeDbContext dbContext,
        IRabbitMqPublisher publisher,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var batchStatus = "success";
        var processedCount = 0;

        try
        {
            var now = DateTimeOffset.UtcNow;
            var leaseExpiresAt = now.Add(LeaseDuration);
            var pendingStatus = OutboxStatus.Pending.ToString();
            var processingStatus = OutboxStatus.Processing.ToString();
            var failedStatus = OutboxStatus.Failed.ToString();

            dbContext.ChangeTracker.Clear();

            var messages = await dbContext.OutboxMessages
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

            if (messages.Count > 0)
            {
                for (var i = 0; i < messages.Count; i++)
                {
                    var message = messages[i];
                    var hasParentContext = !string.IsNullOrEmpty(message.TraceParent)
                        && ActivityContext.TryParse(message.TraceParent, message.TraceState, out var parentContext);

                    using var activity = OutboxSource.StartActivity(
                        $"Outbox.Publish {message.Type}",
                        ActivityKind.Producer,
                        hasParentContext ? parentContext : default(ActivityContext));

                    if (activity != null)
                    {
                        activity.SetTag("messaging.system", "rabbitmq");
                        activity.SetTag("messaging.destination", message.Type);
                        activity.SetTag("outbox.message_id", message.Id.ToString());
                        activity.SetTag("outbox.worker_id", WorkerId);
                        if (!string.IsNullOrEmpty(message.CorrelationId))
                        {
                            activity.SetTag("correlation_id", message.CorrelationId);
                            activity.SetBaggage("correlation_id", message.CorrelationId);
                        }
                    }

                    using var correlationScope = !string.IsNullOrEmpty(message.CorrelationId)
                        ? _logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = message.CorrelationId })
                        : null;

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
                    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                    {
                        activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                        if (IsBrokerConnectionException(ex))
                        {
                            _logger.LogWarning(
                                ex,
                                "Broker connection error while publishing outbox message {MessageId} of type {MessageType}. Preserving message for retry when broker recovers.",
                                message.Id,
                                message.Type);

                            var resetTime = DateTimeOffset.UtcNow;
                            for (var j = i; j < messages.Count; j++)
                            {
                                var pending = messages[j];
                                pending.Attempts = Math.Max(0, pending.Attempts - 1);
                                pending.Status = pending.Attempts > 0 ? OutboxStatus.Failed : OutboxStatus.Pending;
                                pending.LeasedBy = null;
                                pending.LeaseExpiresAtUtc = null;
                                pending.LastUpdatedUtc = resetTime;
                            }

                            await dbContext.SaveChangesAsync(cancellationToken);
                            throw;
                        }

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

            var refreshNow = DateTimeOffset.UtcNow;
            if (!cancellationToken.IsCancellationRequested
                && (processedCount > 0 || refreshNow - _lastMetricsRefreshUtc >= MetricsRefreshInterval))
            {
                try
                {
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

                    _lastMetricsRefreshUtc = refreshNow;
                }
                catch (Exception ex) when (ex is not OperationCanceledException && !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogDebug(ex, "Failed to refresh outbox pending metrics.");
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }
}
