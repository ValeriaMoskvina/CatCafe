using CatCafe.Server.Infrastructure.Messaging;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CatCafe.Server.UnitTests.Messaging;

public class OutboxProcessorBackgroundServiceTests
{
    private CatCafeDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new CatCafeDbContext(options);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenPublishSucceeds_MarksMessageAsCompletedAndClearsLease()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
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
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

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

        var serviceScopeFactoryMock = new Mock<IServiceScopeFactory>();
        var processor = new OutboxProcessorBackgroundService(
            serviceScopeFactoryMock.Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-1");

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        processed.Should().Be(1);
        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.Status.Should().Be(OutboxStatus.Completed);
        updated.ProcessedOnUtc.Should().NotBeNull();
        updated.LastUpdatedUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
        updated.Attempts.Should().Be(1);
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeNull();
        updated.Error.Should().BeNull();
        updated.IsDeadLetter.Should().BeFalse();
        publisherMock.Verify(p => p.PublishAsync(
            message.Type,
            message.Content,
            message.TraceParent,
            message.TraceState,
            message.CorrelationId,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageHasTraceContext_PropagatesToPublisher()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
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
            RetryCount = 0,
            IsDeadLetter = false,
            TraceParent = traceParent,
            TraceState = traceState,
            CorrelationId = correlationId
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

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
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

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
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatFedDomainEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            Status = OutboxStatus.Pending,
            Attempts = 0
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("RabbitMQ connection refused"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-1");

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        processed.Should().Be(1);
        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.Status.Should().Be(OutboxStatus.Failed);
        updated.ProcessedOnUtc.Should().BeNull();
        updated.Attempts.Should().Be(1);
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeAfter(DateTimeOffset.UtcNow);
        updated.IsDeadLetter.Should().BeFalse();
        updated.Error.Should().Contain("RabbitMQ connection refused");
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenAttemptsReachMax_MarksMessageAsDeadLetter()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatFedDomainEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            Status = OutboxStatus.Pending,
            Attempts = 4
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Persistent broker crash"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "test-worker-1");

        await processor.ProcessBatchAsync(db, publisherMock.Object);

        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.Attempts.Should().Be(5);
        updated.Status.Should().Be(OutboxStatus.DeadLetter);
        updated.IsDeadLetter.Should().BeTrue("After 5 attempts, message must be marked as DeadLetter");
        updated.ProcessedOnUtc.Should().BeNull();
        updated.LeasedBy.Should().BeNull();
        updated.LeaseExpiresAtUtc.Should().BeNull();
        updated.Error.Should().Contain("Persistent broker crash");
    }

    [Fact]
    public async Task ProcessBatchAsync_DeadLetteredMessages_AreSkippedByProcessor()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var poisonPillId = Guid.NewGuid();
        var normalMsgId = Guid.NewGuid();

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = poisonPillId,
            Type = "PoisonPillEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-10),
            Status = OutboxStatus.DeadLetter,
            Attempts = 5
        });

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = normalMsgId,
            Type = "NormalEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            Status = OutboxStatus.Pending,
            Attempts = 0
        });
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        processed.Should().Be(1);
        publisherMock.Verify(p => p.PublishAsync("NormalEvent", "{}", It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        publisherMock.Verify(p => p.PublishAsync("PoisonPillEvent", It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageIsLeasedByAnotherWorkerAndNotExpired_IsSkipped()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var activeLeaseId = Guid.NewGuid();

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = activeLeaseId,
            Type = "ActiveLeaseEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-1),
            Status = OutboxStatus.Processing,
            Attempts = 1,
            LeasedBy = "worker-alpha",
            LeaseExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(5) // Still active!
        });
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "worker-beta");

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        processed.Should().Be(0, "active lease owned by another worker must be protected");
        publisherMock.Verify(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);

        var unchanged = await db.OutboxMessages.FirstAsync(m => m.Id == activeLeaseId);
        unchanged.LeasedBy.Should().Be("worker-alpha");
        unchanged.Status.Should().Be(OutboxStatus.Processing);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenMessageLeaseExpired_IsTakenOverByAnotherWorker()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var expiredLeaseId = Guid.NewGuid();

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = expiredLeaseId,
            Type = "CrashedWorkerEvent",
            Content = "{\"key\":\"value\"}",
            OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            Status = OutboxStatus.Processing,
            Attempts = 1,
            LeasedBy = "crashed-worker-dead",
            LeaseExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(-10) // Expired 10 seconds ago!
        });
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync("CrashedWorkerEvent", "{\"key\":\"value\"}", It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance,
            "rescuing-worker-alive");

        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        processed.Should().Be(1, "expired lease must be automatically reclaimed by living worker");
        publisherMock.Verify(p => p.PublishAsync("CrashedWorkerEvent", "{\"key\":\"value\"}", It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);

        var reclaimed = await db.OutboxMessages.FirstAsync(m => m.Id == expiredLeaseId);
        reclaimed.Status.Should().Be(OutboxStatus.Completed);
        reclaimed.Attempts.Should().Be(2, "attempt count should increment upon taking over the lease");
        reclaimed.ProcessedOnUtc.Should().NotBeNull();
        reclaimed.LeasedBy.Should().BeNull();
        reclaimed.LeaseExpiresAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenBrokerUnreachableException_DoesNotIncrementRetryCount_AndThrows()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatFedDomainEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            RetryCount = 0,
            IsDeadLetter = false
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RabbitMQ.Client.Exceptions.BrokerUnreachableException(new Exception("Host unreachable")));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        var act = async () => await processor.ProcessBatchAsync(db, publisherMock.Object);

        await act.Should().ThrowAsync<RabbitMQ.Client.Exceptions.BrokerUnreachableException>();

        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.RetryCount.Should().Be(0, "Broker connection errors must not count against message retry count");
        updated.IsDeadLetter.Should().BeFalse("Broker outage must not cause messages to be dead-lettered");
        updated.ProcessedOnUtc.Should().BeNull();
    }

    [Theory]
    [InlineData(typeof(RabbitMQ.Client.Exceptions.BrokerUnreachableException))]
    [InlineData(typeof(RabbitMQ.Client.Exceptions.ConnectFailureException))]
    [InlineData(typeof(System.Net.Sockets.SocketException))]
    [InlineData(typeof(TimeoutException))]
    public void IsBrokerConnectionException_DetectsTransportAndNetworkExceptions(Type exceptionType)
    {
        Exception ex;
        if (exceptionType == typeof(RabbitMQ.Client.Exceptions.BrokerUnreachableException))
        {
            ex = new RabbitMQ.Client.Exceptions.BrokerUnreachableException(new Exception("Inner error"));
        }
        else if (exceptionType == typeof(RabbitMQ.Client.Exceptions.ConnectFailureException))
        {
            ex = new RabbitMQ.Client.Exceptions.ConnectFailureException("Connection failed", new Exception());
        }
        else
        {
            ex = (Exception)Activator.CreateInstance(exceptionType)!;
        }

        OutboxProcessorBackgroundService.IsBrokerConnectionException(ex).Should().BeTrue();
    }
}
