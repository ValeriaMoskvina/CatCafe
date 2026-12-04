using System.Collections.Concurrent;
using CatCafe.Server.Infrastructure.Messaging;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Npgsql;
using RabbitMQ.Client.Exceptions;

namespace CatCafe.Server.IntegrationTests.Persistence;

[Collection("ServerIntegration")]
public class OutboxProcessorIntegrationTests : IAsyncLifetime
{
    private readonly string _connectionString;
    private DbContextOptions<CatCafeDbContext> _dbOptions = null!;

    public OutboxProcessorIntegrationTests(CatCafeWebApplicationFactory factory)
    {
        var csBuilder = new NpgsqlConnectionStringBuilder(factory.PostgresConnectionString)
        {
            Database = $"catcafe_outbox_{Guid.NewGuid():N}"
        };
        _connectionString = csBuilder.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        _dbOptions = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseNpgsql(_connectionString)
            .Options;

        await using var db = new CatCafeDbContext(_dbOptions);
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = new CatCafeDbContext(_dbOptions);
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenPublishSucceeds_MarksMessageAsCompletedAndClearsLease()
    {
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatCreatedDomainEvent",
            Content = "{\"catId\":\"" + msgId + "\"}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            Status = OutboxStatus.Pending,
            Attempts = 0
        };

        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(message);
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                message.Type,
                message.Content,
                message.TraceParent,
                message.TraceState,
                message.CorrelationId,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-1");

        int processed;
        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            processed = await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        processed.Should().Be(1);
        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var updated = await verifyDb.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == msgId);
        updated.Status.Should().Be(OutboxStatus.Completed);
        updated.ProcessedOnUtc.Should().NotBeNull();
        updated.Attempts.Should().Be(1);
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeNull();
        updated.Error.Should().BeNull();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageHasTraceContext_PropagatesToPublisher()
    {
        var msgId = Guid.NewGuid();
        var traceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        var traceState = "rojo=1";
        var correlationId = "test-corr-id";

        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatCreatedDomainEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            Status = OutboxStatus.Pending,
            Attempts = 0,
            TraceParent = traceParent,
            TraceState = traceState,
            CorrelationId = correlationId
        };

        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(message);
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                message.Type,
                message.Content,
                traceParent,
                traceState,
                correlationId,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-trace");

        int processed;
        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            processed = await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        processed.Should().Be(1);
        publisherMock.Verify(p => p.PublishAsync(
            message.Type,
            message.Content,
            traceParent,
            traceState,
            correlationId,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenPublishFails_IncrementsAttemptsSetsFailedStatusAndSchedulesBackoff()
    {
        var msgId = Guid.NewGuid();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(new OutboxMessage
            {
                Id = msgId,
                Type = "CatFedDomainEvent",
                Content = "{}",
                OccurredOnUtc = DateTimeOffset.UtcNow,
                Status = OutboxStatus.Pending,
                Attempts = 0
            });
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Serialization mismatch"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-fail");

        int processed;
        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            processed = await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        processed.Should().Be(1);
        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var updated = await verifyDb.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == msgId);
        updated.Status.Should().Be(OutboxStatus.Failed);
        updated.ProcessedOnUtc.Should().BeNull();
        updated.Attempts.Should().Be(1);
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeAfter(DateTimeOffset.UtcNow);
        updated.IsDeadLetter.Should().BeFalse();
        updated.Error.Should().Contain("Serialization mismatch");
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenAttemptsReachMax_MarksMessageAsDeadLetter()
    {
        var msgId = Guid.NewGuid();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(new OutboxMessage
            {
                Id = msgId,
                Type = "CatFedDomainEvent",
                Content = "{}",
                OccurredOnUtc = DateTimeOffset.UtcNow,
                Status = OutboxStatus.Pending,
                Attempts = 4
            });
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Persistent crash"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-dlq");

        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var updated = await verifyDb.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == msgId);
        updated.Attempts.Should().Be(5);
        updated.Status.Should().Be(OutboxStatus.DeadLetter);
        updated.IsDeadLetter.Should().BeTrue();
        updated.ProcessedOnUtc.Should().BeNull();
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageLeaseActive_IsSkippedByOtherWorker()
    {
        var activeLeaseId = Guid.NewGuid();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(new OutboxMessage
            {
                Id = activeLeaseId,
                Type = "ActiveLeaseEvent",
                Content = "{}",
                OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-1),
                Status = OutboxStatus.Processing,
                Attempts = 1,
                LeasedBy = "worker-alpha",
                LeaseExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(5)
            });
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "worker-beta");

        int processed;
        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            processed = await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        processed.Should().Be(0);
        publisherMock.Verify(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageLeaseExpired_IsTakenOverByAnotherWorker()
    {
        var expiredLeaseId = Guid.NewGuid();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(new OutboxMessage
            {
                Id = expiredLeaseId,
                Type = "CrashedWorkerEvent",
                Content = "{\"key\":\"value\"}",
                OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
                Status = OutboxStatus.Processing,
                Attempts = 1,
                LeasedBy = "crashed-worker-dead",
                LeaseExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(-10)
            });
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync("CrashedWorkerEvent", "{\"key\":\"value\"}", It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "rescuing-worker-alive");

        int processed;
        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            processed = await processor.ProcessBatchAsync(processDb, publisherMock.Object);
        }

        processed.Should().Be(1);
        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var reclaimed = await verifyDb.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == expiredLeaseId);
        reclaimed.Status.Should().Be(OutboxStatus.Completed);
        reclaimed.Attempts.Should().Be(2);
        reclaimed.ProcessedOnUtc.Should().NotBeNull();
        reclaimed.LeasedBy.Should().BeNull();
        reclaimed.LeaseExpiresAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenBrokerUnreachableException_DoesNotBurnAttemptsAndThrows()
    {
        var msgId = Guid.NewGuid();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            setupDb.OutboxMessages.Add(new OutboxMessage
            {
                Id = msgId,
                Type = "CatFedDomainEvent",
                Content = "{}",
                OccurredOnUtc = DateTimeOffset.UtcNow,
                Status = OutboxStatus.Pending,
                Attempts = 0
            });
            await setupDb.SaveChangesAsync();
        }

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BrokerUnreachableException(new Exception("Host unreachable")));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-broker-down");

        await using (var processDb = new CatCafeDbContext(_dbOptions))
        {
            var act = async () => await processor.ProcessBatchAsync(processDb, publisherMock.Object);
            await act.Should().ThrowAsync<BrokerUnreachableException>();
        }

        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var updated = await verifyDb.OutboxMessages.AsNoTracking().FirstAsync(m => m.Id == msgId);
        updated.Attempts.Should().Be(0);
        updated.Status.Should().Be(OutboxStatus.Pending);
        updated.IsDeadLetter.Should().BeFalse();
        updated.LeasedBy.Should().BeNull();
        updated.ProcessedOnUtc.Should().BeNull();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenConcurrentWorkersClaimWithSkipLocked_PublishesEachMessageExactlyOnce()
    {
        var ids = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToList();
        await using (var setupDb = new CatCafeDbContext(_dbOptions))
        {
            foreach (var (id, index) in ids.Select((id, index) => (id, index)))
            {
                setupDb.OutboxMessages.Add(new OutboxMessage
                {
                    Id = id,
                    Type = "CatCreatedDomainEvent",
                    Content = $"{{\"seq\":{index}}}",
                    OccurredOnUtc = DateTimeOffset.UtcNow.AddMilliseconds(index),
                    Status = OutboxStatus.Pending,
                    Attempts = 0
                });
            }
            await setupDb.SaveChangesAsync();
        }

        var publishedPayloads = new ConcurrentBag<string>();
        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string?, string?, string?, CancellationToken>((_, content, _, _, _, _) =>
            {
                publishedPayloads.Add(content);
            })
            .Returns(async () => await Task.Delay(25));

        async Task RunWorkerAsync(string workerId)
        {
            var processor = new OutboxProcessorBackgroundService(
                new Mock<IServiceScopeFactory>().Object,
                NullLogger<OutboxProcessorBackgroundService>.Instance,
                workerId)
            {
                BatchSize = 3
            };

            while (true)
            {
                await using var db = new CatCafeDbContext(_dbOptions);
                var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);
                if (processed == 0)
                {
                    break;
                }
            }
        }

        await Task.WhenAll(
            RunWorkerAsync("worker-concurrent-1"),
            RunWorkerAsync("worker-concurrent-2"),
            RunWorkerAsync("worker-concurrent-3"));

        publishedPayloads.Should().HaveCount(ids.Count);
        publishedPayloads.Distinct().Should().HaveCount(ids.Count);

        await using var verifyDb = new CatCafeDbContext(_dbOptions);
        var statuses = await verifyDb.OutboxMessages
            .AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .Select(m => m.Status)
            .ToListAsync();

        statuses.Should().AllBeEquivalentTo(OutboxStatus.Completed);
    }
}
