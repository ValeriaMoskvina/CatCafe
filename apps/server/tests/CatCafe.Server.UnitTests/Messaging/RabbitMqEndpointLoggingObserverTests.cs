using System;
using System.Threading.Tasks;
using CatCafe.Server.Infrastructure.Messaging;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class RabbitMqEndpointLoggingObserverTests
{
    private readonly Mock<ILogger<RabbitMqEndpointLoggingObserver>> _loggerMock = new();
    private readonly RabbitMqEndpointLoggingObserver _observer;

    public RabbitMqEndpointLoggingObserverTests()
    {
        _observer = new RabbitMqEndpointLoggingObserver(_loggerMock.Object);
    }

    [Fact]
    public void SanitizeUri_WhenUriContainsCredentials_StripsUserNameAndPassword()
    {
        var uri = new Uri("rabbitmq://admin:superSecretPass123@localhost:5672/catcafe.vhost");

        var sanitized = RabbitMqEndpointLoggingObserver.SanitizeUri(uri);

        sanitized.Should().Be("rabbitmq://localhost:5672/catcafe.vhost");
        sanitized.Should().NotContain("admin");
        sanitized.Should().NotContain("superSecretPass123");
    }

    [Fact]
    public void SanitizeUri_WhenUriIsNull_ReturnsUnknown()
    {
        var sanitized = RabbitMqEndpointLoggingObserver.SanitizeUri(null);

        sanitized.Should().Be("unknown");
    }

    [Fact]
    public async Task Ready_LogsInformation_WithSanitizedEndpoint()
    {
        var readyMock = new Mock<ReceiveEndpointReady>();
        readyMock.Setup(r => r.InputAddress)
            .Returns(new Uri("rabbitmq://user:pass@localhost:5672/catcafe-server.events"));

        await _observer.Ready(readyMock.Object);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("RabbitMQ connection established") &&
                                              !v.ToString()!.Contains("pass") &&
                                              !v.ToString()!.Contains("user")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Faulted_LogsWarning_WithSanitizedEndpointAndReason()
    {
        var faultedMock = new Mock<ReceiveEndpointFaulted>();
        faultedMock.Setup(f => f.InputAddress)
            .Returns(new Uri("rabbitmq://user:pass@localhost:5672/catcafe-server.events"));
        var innerException = new System.Net.Sockets.SocketException(10061);
        var exception = new MassTransit.RabbitMqConnectionException("Broker unreachable", innerException);
        faultedMock.Setup(f => f.Exception).Returns(exception);

        await _observer.Faulted(faultedMock.Object);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("RabbitMQ connection lost") &&
                                              !v.ToString()!.Contains("pass") &&
                                              !v.ToString()!.Contains("user")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task StoppingAndCompleted_LogInformation()
    {
        var stoppingMock = new Mock<ReceiveEndpointStopping>();
        stoppingMock.Setup(s => s.InputAddress).Returns(new Uri("rabbitmq://localhost/test"));
        var completedMock = new Mock<ReceiveEndpointCompleted>();
        completedMock.Setup(c => c.InputAddress).Returns(new Uri("rabbitmq://localhost/test"));

        await _observer.Stopping(stoppingMock.Object);
        await _observer.Completed(completedMock.Object);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("stopping")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("completed")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
