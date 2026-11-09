using CatCafe.Server.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxProcessorBackgroundService : BackgroundService
{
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
                catch (Exception ex)
                {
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

        return messages.Count;
    }
}
