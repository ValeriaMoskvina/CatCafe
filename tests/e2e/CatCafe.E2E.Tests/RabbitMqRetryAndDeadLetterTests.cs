using System.Text;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.E2E.Tests.Fixtures;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Infrastructure;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RabbitMQ.Client;
using Xunit;

namespace CatCafe.E2E.Tests;

[Collection("E2E")]
public sealed class RabbitMqRetryAndDeadLetterTests
{
    private readonly E2EEnvironmentFixture _env;

    public RabbitMqRetryAndDeadLetterTests(E2EEnvironmentFixture env)
    {
        _env = env;
    }

    private async Task DeclareDlqBindingAsync(string queueName)
    {
        var factory = new ConnectionFactory
        {
            HostName = _env.RabbitMqHost,
            Port = _env.RabbitMqPort,
            UserName = _env.RabbitMqUser,
            Password = _env.RabbitMqPassword
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync("catcafe.events.dlx", ExchangeType.Direct, durable: true, autoDelete: false);
        var dlqArgs = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };
        var dlqName = $"{queueName}.dlq";
        await channel.QueueDeclareAsync(dlqName, durable: true, exclusive: false, autoDelete: false, arguments: dlqArgs);
        await channel.QueueBindAsync(dlqName, "catcafe.events.dlx", queueName);
    }

    private async Task<BasicGetResult?> WaitForDeadLetterMessageAsync(string dlqName, TimeSpan timeout, string? expectedSubstring = null)
    {
        var factory = new ConnectionFactory
        {
            HostName = _env.RabbitMqHost,
            Port = _env.RabbitMqPort,
            UserName = _env.RabbitMqUser,
            Password = _env.RabbitMqPassword
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            var result = await channel.BasicGetAsync(dlqName, autoAck: true);
            if (result != null)
            {
                if (string.IsNullOrEmpty(expectedSubstring))
                {
                    return result;
                }

                var body = Encoding.UTF8.GetString(result.Body.ToArray());
                if (body.Contains(expectedSubstring, StringComparison.Ordinal))
                {
                    return result;
                }

                continue;
            }
            await Task.Delay(250);
        }

        return null;
    }

    private async Task PublishCatCreatedToTopicAsync(CatCreatedIntegrationEvent message)
    {
        var publisherBus = Bus.Factory.CreateUsingRabbitMq(cfg =>
        {
            cfg.Host(_env.RabbitMqHost, (ushort)_env.RabbitMqPort, "/", h =>
            {
                h.Username(_env.RabbitMqUser);
                h.Password(_env.RabbitMqPassword);
            });

            cfg.Message<CatCreatedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatCreatedIntegrationEvent>(p => p.ExchangeType = "topic");
        });

        await publisherBus.StartAsync();
        try
        {
            await publisherBus.Publish(message, ctx => ctx.SetRoutingKey(EventRoutingKeys.CatCreated));
        }
        finally
        {
            await publisherBus.StopAsync();
        }
    }

    private async Task PublishCatDiedToTopicAsync(CatDiedIntegrationEvent message)
    {
        var publisherBus = Bus.Factory.CreateUsingRabbitMq(cfg =>
        {
            cfg.Host(_env.RabbitMqHost, (ushort)_env.RabbitMqPort, "/", h =>
            {
                h.Username(_env.RabbitMqUser);
                h.Password(_env.RabbitMqPassword);
            });

            cfg.Message<CatDiedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatDiedIntegrationEvent>(p => p.ExchangeType = "topic");
        });

        await publisherBus.StartAsync();
        try
        {
            await publisherBus.Publish(message, ctx => ctx.SetRoutingKey(EventRoutingKeys.CatDied));
        }
        finally
        {
            await publisherBus.StopAsync();
        }
    }

    [Fact]
    public async Task Consumer_TransientFailuresWithinRetryPolicy_SucceedsWithoutDeadLettering()
    {
        var queueName = $"cats-brain.retry.{Guid.NewGuid():N}";
        await DeclareDlqBindingAsync(queueName);

        var attempts = 0;
        var completed = new TaskCompletionSource<Guid>(TaskCreationOptions.RunContinuationsAsynchronously);

        var engineMock = new Mock<ISimulationEngine>();
        engineMock
            .Setup(x => x.HandleCatCreatedAsync(
                It.IsAny<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Callback<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent, CancellationToken>((evt, _) =>
            {
                var attempt = Interlocked.Increment(ref attempts);
                if (attempt <= 2)
                {
                    throw new InvalidOperationException($"Simulated transient failure #{attempt}");
                }
                completed.TrySetResult(evt.CatId);
            })
            .Returns(Task.CompletedTask);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = _env.RabbitMqHost,
                ["RabbitMq:Port"] = _env.RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = _env.RabbitMqUser,
                ["RabbitMq:Password"] = _env.RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = queueName
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(engineMock.Object);
        CatCafe.CatsBrain.Infrastructure.DependencyInjection.AddInfrastructure(services, config);

        await using var provider = services.BuildServiceProvider(true);
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var evt = new CatCreatedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                Guid.NewGuid(),
                "RetryKitty",
                "British",
                "Orange",
                "Male",
                "Normal",
                new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
                new PositionDto(10f, 10f),
                DateTimeOffset.UtcNow);

            await PublishCatCreatedToTopicAsync(evt);

            var result = await completed.Task.WaitAsync(TimeSpan.FromSeconds(15));
            result.Should().Be(catId);
            attempts.Should().Be(3);

            var dlqMessage = await WaitForDeadLetterMessageAsync($"{queueName}.dlq", TimeSpan.FromSeconds(2));
            dlqMessage.Should().BeNull();
        }
        finally
        {
            await bus.StopAsync();
        }
    }

    [Fact]
    public async Task PoisonMessage_WhenRetriesAndDeliveryLimitExhausted_RoutesToRabbitMqDeadLetterQueue()
    {
        var queueName = $"cats-worker.poison.{Guid.NewGuid():N}";
        await DeclareDlqBindingAsync(queueName);

        var attempts = 0;
        var vitalsMock = new Mock<IVitalsEngine>();
        vitalsMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref attempts))
            .ThrowsAsync(new InvalidOperationException("Permanent poison pill failure"));

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = _env.RabbitMqHost,
                ["RabbitMq:Port"] = _env.RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = _env.RabbitMqUser,
                ["RabbitMq:Password"] = _env.RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = queueName
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(vitalsMock.Object);
        CatCafe.CatsWorker.Infrastructure.DependencyInjection.AddInfrastructure(services, config);

        await using var provider = services.BuildServiceProvider(true);
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var evt = new CatCreatedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                Guid.NewGuid(),
                "PoisonKitty",
                "Siamese",
                "Black",
                "Female",
                "Aggressive",
                new CatCoefficientsDto(1.0f, 1.0f, 1.0f),
                new PositionDto(10f, 10f),
                DateTimeOffset.UtcNow);

            await PublishCatCreatedToTopicAsync(evt);

            var dlqResult = await WaitForDeadLetterMessageAsync($"{queueName}.dlq", TimeSpan.FromSeconds(30), catId.ToString());
            dlqResult.Should().NotBeNull("poison message must arrive in RabbitMQ DLQ via catcafe.events.dlx");

            var body = Encoding.UTF8.GetString(dlqResult!.Body.ToArray());
            body.Should().Contain(catId.ToString());
            attempts.Should().BeGreaterThanOrEqualTo(4);
        }
        finally
        {
            await bus.StopAsync();
        }
    }

    [Fact]
    public async Task ServerPoisonMessage_CatDied_WhenRetriesAndDeliveryLimitExhausted_RoutesToDeadLetterQueue()
    {
        var queueName = $"catcafe-server.poison.{Guid.NewGuid():N}";
        await DeclareDlqBindingAsync(queueName);

        var catId = Guid.NewGuid();
        var attempts = 0;
        var catRepoMock = new Mock<ICatRepository>();
        catRepoMock
            .Setup(r => r.GetByIdAsync(catId, It.IsAny<CancellationToken>()))
            .Callback(() => Interlocked.Increment(ref attempts))
            .ThrowsAsync(new InvalidOperationException("Simulated server consumer persistence failure"));

        var unitOfWorkMock = new Mock<IUnitOfWork>();
        var broadcasterMock = new Mock<ICatEventsBroadcaster>();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _env.PostgresConnectionString,
                ["RabbitMq:HostName"] = _env.RabbitMqHost,
                ["RabbitMq:Port"] = _env.RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = _env.RabbitMqUser,
                ["RabbitMq:Password"] = _env.RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:ServerQueueName"] = queueName
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        CatCafe.Server.Infrastructure.DependencyInjection.AddInfrastructure(services, config, _env.PostgresConnectionString);
        services.AddScoped(_ => catRepoMock.Object);
        services.AddScoped(_ => unitOfWorkMock.Object);
        services.AddScoped(_ => broadcasterMock.Object);

        await using var provider = services.BuildServiceProvider(true);
        var bus = provider.GetRequiredService<IBusControl>();
        await bus.StartAsync();

        try
        {
            var evt = new CatDiedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                DateTimeOffset.UtcNow,
                "Starvation",
                DateTimeOffset.UtcNow);

            await PublishCatDiedToTopicAsync(evt);

            var dlqResult = await WaitForDeadLetterMessageAsync($"{queueName}.dlq", TimeSpan.FromSeconds(30), catId.ToString());
            dlqResult.Should().NotBeNull("server poison message must arrive in RabbitMQ DLQ via catcafe.events.dlx");

            var body = Encoding.UTF8.GetString(dlqResult!.Body.ToArray());
            body.Should().Contain(catId.ToString());
            attempts.Should().BeGreaterThanOrEqualTo(4);
        }
        finally
        {
            await bus.StopAsync();
        }
    }
}
