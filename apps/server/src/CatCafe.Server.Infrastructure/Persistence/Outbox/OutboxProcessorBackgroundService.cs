using CatCafe.Server.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public class OutboxProcessorBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OutboxProcessorBackgroundService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CatCafeDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IRabbitMqPublisher>();

                await using var transaction = await dbContext.Database.BeginTransactionAsync(stoppingToken);

                var messages = await dbContext.OutboxMessages
                    .FromSqlRaw(@"
                        SELECT * FROM ""outbox_messages""
                        WHERE ""processed_on_utc"" IS NULL
                        ORDER BY ""occurred_on_utc""
                        LIMIT 20
                        FOR UPDATE SKIP LOCKED")
                    .ToListAsync(stoppingToken);

                if (messages.Count > 0)
                {
                    foreach (var message in messages)
                    {
                        await publisher.PublishAsync(message.Type, message.Content, stoppingToken);
                        message.ProcessedOnUtc = DateTimeOffset.UtcNow;
                    }

                    await dbContext.SaveChangesAsync(stoppingToken);
                    await transaction.CommitAsync(stoppingToken);
                }
                else
                {
                    await transaction.CommitAsync(stoppingToken);
                    await Task.Delay(500, stoppingToken);
                }
            }
            catch
            {
                await Task.Delay(2000, stoppingToken);
            }
        }
    }
}

