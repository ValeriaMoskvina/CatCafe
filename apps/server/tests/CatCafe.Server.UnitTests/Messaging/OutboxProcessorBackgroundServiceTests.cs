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
    public async Task ProcessBatchAsync_WhenPublishSucceeds_MarksMessageAsProcessed()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatCreatedDomainEvent",
            Content = "{\"catId\":\"" + msgId + "\"}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            RetryCount = 0,
            IsDeadLetter = false
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(message.Type, message.Content, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var serviceScopeFactoryMock = new Mock<IServiceScopeFactory>();
        var processor = new OutboxProcessorBackgroundService(
            serviceScopeFactoryMock.Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        // Act
        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        // Assert
        processed.Should().Be(1);
        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.ProcessedOnUtc.Should().NotBeNull();
        updated.Error.Should().BeNull();
        updated.IsDeadLetter.Should().BeFalse();
        publisherMock.Verify(p => p.PublishAsync(message.Type, message.Content, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenPublishFails_IncrementsRetryCountAndSetsError()
    {
        // Arrange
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
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("RabbitMQ connection refused"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        // Act
        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        // Assert
        processed.Should().Be(1);
        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.ProcessedOnUtc.Should().BeNull();
        updated.RetryCount.Should().Be(1);
        updated.IsDeadLetter.Should().BeFalse();
        updated.Error.Should().Contain("RabbitMQ connection refused");
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenRetryCountReachesMax_MarksMessageAsDeadLetter()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var msgId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = msgId,
            Type = "CatFedDomainEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            RetryCount = 4, // 4 retries already happened, this will be 5th
            IsDeadLetter = false
        };
        db.OutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Persistent broker crash"));

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        // Act
        await processor.ProcessBatchAsync(db, publisherMock.Object);

        // Assert
        var updated = await db.OutboxMessages.FirstAsync(m => m.Id == msgId);
        updated.RetryCount.Should().Be(5);
        updated.IsDeadLetter.Should().BeTrue("After 5 retries, message must be dead-lettered to unblock the queue");
        updated.ProcessedOnUtc.Should().BeNull();
        updated.Error.Should().Contain("Persistent broker crash");
    }

    [Fact]
    public async Task ProcessBatchAsync_DeadLetteredMessages_AreSkippedByProcessor()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateDbContext(dbName);
        var poisonPillId = Guid.NewGuid();
        var normalMsgId = Guid.NewGuid();

        // 1. Poison pill already dead lettered
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = poisonPillId,
            Type = "PoisonPillEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow.AddMinutes(-10),
            RetryCount = 5,
            IsDeadLetter = true
        });

        // 2. Normal unprocessed message
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = normalMsgId,
            Type = "NormalEvent",
            Content = "{}",
            OccurredOnUtc = DateTimeOffset.UtcNow,
            RetryCount = 0,
            IsDeadLetter = false
        });
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IRabbitMqPublisher>();
        publisherMock
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var processor = new OutboxProcessorBackgroundService(
            new Mock<IServiceScopeFactory>().Object,
            NullLogger<OutboxProcessorBackgroundService>.Instance);

        // Act
        var processed = await processor.ProcessBatchAsync(db, publisherMock.Object);

        // Assert: only the normal message is processed
        processed.Should().Be(1);
        publisherMock.Verify(p => p.PublishAsync("NormalEvent", "{}", It.IsAny<CancellationToken>()), Times.Once);
        publisherMock.Verify(p => p.PublishAsync("PoisonPillEvent", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
