using System;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Infrastructure.Messaging;

public sealed class RabbitMqEndpointLoggingObserver : IReceiveEndpointObserver
{
    private readonly ILogger<RabbitMqEndpointLoggingObserver> _logger;

    public RabbitMqEndpointLoggingObserver(ILogger<RabbitMqEndpointLoggingObserver> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task Ready(ReceiveEndpointReady ready)
    {
        _logger.LogInformation(
            "RabbitMQ connection established. Receive endpoint is ready: {Endpoint}",
            SanitizeUri(ready.InputAddress));
        return Task.CompletedTask;
    }

    public Task Faulted(ReceiveEndpointFaulted faulted)
    {
        var reason = faulted.Exception?.GetBaseException()?.Message ?? "Unknown error";
        _logger.LogWarning(
            faulted.Exception,
            "RabbitMQ connection lost or receive endpoint faulted: {Endpoint}. Reason: {Reason}",
            SanitizeUri(faulted.InputAddress),
            reason);
        return Task.CompletedTask;
    }

    public Task Stopping(ReceiveEndpointStopping stopping)
    {
        _logger.LogInformation(
            "RabbitMQ receive endpoint stopping: {Endpoint}",
            SanitizeUri(stopping.InputAddress));
        return Task.CompletedTask;
    }

    public Task Completed(ReceiveEndpointCompleted completed)
    {
        _logger.LogInformation(
            "RabbitMQ receive endpoint completed: {Endpoint}",
            SanitizeUri(completed.InputAddress));
        return Task.CompletedTask;
    }

    public static string SanitizeUri(Uri? uri)
    {
        if (uri == null) return "unknown";
        var builder = new UriBuilder(uri)
        {
            UserName = string.Empty,
            Password = string.Empty
        };
        return builder.Uri.ToString();
    }
}
