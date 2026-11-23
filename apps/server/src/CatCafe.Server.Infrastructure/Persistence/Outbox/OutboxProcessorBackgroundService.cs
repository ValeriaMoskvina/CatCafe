using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using CatCafe.Server.Infrastructure.Configuration;
using CatCafe.Server.Infrastructure.Messaging;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client.Exceptions;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxProcessorBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessorBackgroundService> _logger;
    private readonly RabbitMqRetryOptions _retryOptions;
    public const int MaxRetryAttempts = 5;

    public OutboxProcessorBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxProcessorBackgroundService> logger,
        IOptions<RabbitMqOptions>? options = null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _retryOptions = options?.Value?.Retry ?? new RabbitMqRetryOptions();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessorBackgroundService started.");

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
                _logger.LogError(ex, "An error occurred while processing outbox messages.");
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

        _logger.LogInformation("OutboxProcessorBackgroundService stopped.");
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
                try
                {
                    await publisher.PublishAsync(message.Type, message.Content, cancellationToken);
                    message.ProcessedOnUtc = DateTimeOffset.UtcNow;
                    message.Error = null;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    if (IsBrokerConnectionException(ex))
                    {
                        _logger.LogWarning(
                            ex,
                            "Broker connection error while publishing outbox message {MessageId} of type {MessageType}. Preserving message for retry when broker recovers.",
                            message.Id,
                            message.Type);

                        await dbContext.SaveChangesAsync(cancellationToken);
                        if (transaction != null)
                        {
                            await transaction.CommitAsync(cancellationToken);
                        }

                        throw;
                    }

                    message.RetryCount++;
                    message.Error = ex.Message;
                    if (message.RetryCount >= MaxRetryAttempts)
                    {
                        message.IsDeadLetter = true;
                        _logger.LogError(
                            ex,
                            "Failed to publish outbox message {MessageId} of type {MessageType}. Max retries reached ({MaxRetries}), marked as dead-letter.",
                            message.Id,
                            message.Type,
                            MaxRetryAttempts);
                    }
                    else
                    {
                        _logger.LogWarning(
                            ex,
                            "Failed to publish outbox message {MessageId} of type {MessageType}. Retry {RetryCount}/{MaxRetries}.",
                            message.Id,
                            message.Type,
                            message.RetryCount,
                            MaxRetryAttempts);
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

        return messages.Count;
    }
}
