using CatCafe.Contracts.Events;
using MassTransit;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace CatCafe.CatsWorker.Tests.Fixtures;

public sealed class CatsWorkerRabbitMqFixture : IAsyncLifetime
{
    private RabbitMqContainer? _rabbitMqContainer;
    private IBusControl? _publisherBus;

    public string HostName { get; private set; } = "localhost";
    public int Port { get; private set; } = 5672;
    public string UserName { get; private set; } = "catcafe";
    public string Password { get; private set; } = "catcafe_pass";

    public async Task InitializeAsync()
    {
        var externalHost = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_HOST");
        if (!string.IsNullOrWhiteSpace(externalHost))
        {
            HostName = externalHost;
            if (int.TryParse(Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_PORT"), out var port))
            {
                Port = port;
            }
            UserName = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_USER") ?? "catcafe";
            Password = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_PASSWORD") ?? "catcafe_pass";
        }
        else
        {
            _rabbitMqContainer = new RabbitMqBuilder("rabbitmq:3.13-management-alpine")
                .WithUsername(UserName)
                .WithPassword(Password)
                .Build();

            await _rabbitMqContainer.StartAsync();
            var uri = new Uri(_rabbitMqContainer.GetConnectionString());
            HostName = uri.Host;
            Port = uri.Port;
        }

        var factory = new ConnectionFactory
        {
            HostName = HostName,
            Port = Port,
            UserName = UserName,
            Password = Password
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync("catcafe.events.dlx", ExchangeType.Direct, durable: true, autoDelete: false);
        var dlqArgs = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };
        await channel.QueueDeclareAsync("cats-worker.events.dlq", durable: true, exclusive: false, autoDelete: false, arguments: dlqArgs);
        await channel.QueueBindAsync("cats-worker.events.dlq", "catcafe.events.dlx", "cats-worker.events");

        _publisherBus = Bus.Factory.CreateUsingRabbitMq(cfg =>
        {
            cfg.Host(HostName, (ushort)Port, "/", h =>
            {
                h.Username(UserName);
                h.Password(Password);
            });

            cfg.Message<CatCreatedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatCreatedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatFedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatFedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatPettedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatPettedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatVitalsEffectIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatVitalsEffectIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatActionChangedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatActionChangedIntegrationEvent>(p => p.ExchangeType = "topic");
        });

        await _publisherBus.StartAsync();
    }

    public Task PublishToTopicAsync<T>(T message, string routingKey) where T : class
    {
        return _publisherBus!.Publish(message, ctx => ctx.SetRoutingKey(routingKey));
    }

    public async Task DisposeAsync()
    {
        if (_publisherBus != null)
        {
            await _publisherBus.StopAsync();
        }

        if (_rabbitMqContainer != null)
        {
            await _rabbitMqContainer.DisposeAsync();
        }
    }
}

[CollectionDefinition("CatsWorkerRabbitMq")]
public sealed class CatsWorkerRabbitMqCollection : ICollectionFixture<CatsWorkerRabbitMqFixture>
{
}
