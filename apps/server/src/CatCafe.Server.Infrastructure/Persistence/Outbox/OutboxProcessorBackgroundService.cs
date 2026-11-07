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

                List<OutboxMessage> messages;
                IDbContextTransaction? transaction = null;

                if (dbContext.Database.IsRelational())
                {
                    transaction = await dbContext.Database.BeginTransactionAsync(stoppingToken);
                    messages = await dbContext.OutboxMessages
                        .FromSqlRaw(@"
                            SELECT * FROM ""outbox_messages""
                            WHERE ""processed_on_utc"" IS NULL
                            ORDER BY ""occurred_on_utc""
                            LIMIT 20
                            FOR UPDATE SKIP LOCKED")
                        .ToListAsync(stoppingToken);
                }
                else
                {
                    messages = await dbContext.OutboxMessages
                        .Where(m => m.ProcessedOnUtc == null)
                        .OrderBy(m => m.OccurredOnUtc)
                        .Take(20)
                        .ToListAsync(stoppingToken);
                }

                if (messages.Count > 0)
                {
                    foreach (var message in messages)
                    {
                        try
                        {
                            await publisher.PublishAsync(message.Type, message.Content, stoppingToken);
                            message.ProcessedOnUtc = DateTimeOffset.UtcNow;
                            message.Error = null;
                        }
                        catch (Exception ex)
                        {
                            message.Error = ex.Message;
                            _logger.LogError(ex, "Failed to publish outbox message {MessageId} of type {MessageType}.", message.Id, message.Type);
                        }
                    }

                    await dbContext.SaveChangesAsync(stoppingToken);
                    if (transaction != null)
                    {
                        await transaction.CommitAsync(stoppingToken);
                    }
                }
                else
                {
                    if (transaction != null)
                    {
                        await transaction.CommitAsync(stoppingToken);
                    }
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
}
