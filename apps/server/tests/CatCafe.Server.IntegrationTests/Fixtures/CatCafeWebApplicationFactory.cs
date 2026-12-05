using System.Net.Http.Headers;
using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Security;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace CatCafe.Server.IntegrationTests.Fixtures;

public class CatCafeWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;
    private RabbitMqContainer? _rabbitMqContainer;
    private IBusControl? _publisherBus;

    public string PostgresConnectionString { get; private set; } = string.Empty;
    public string RabbitMqHost { get; private set; } = "localhost";
    public int RabbitMqPort { get; private set; } = 5672;
    public string RabbitMqUser { get; private set; } = "catcafe";
    public string RabbitMqPassword { get; private set; } = "catcafe_pass";

    public async Task InitializeAsync()
    {
        var externalPostgres = Environment.GetEnvironmentVariable("CATCAFE_TEST_POSTGRES_CONNECTION");
        if (!string.IsNullOrWhiteSpace(externalPostgres))
        {
            PostgresConnectionString = externalPostgres;
        }
        else
        {
            _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
                .WithDatabase("catcafe_test")
                .WithUsername("postgres")
                .WithPassword("postgres")
                .Build();

            await _postgresContainer.StartAsync();
            PostgresConnectionString = _postgresContainer.GetConnectionString();
        }

        var externalRabbitHost = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_HOST");
        if (!string.IsNullOrWhiteSpace(externalRabbitHost))
        {
            RabbitMqHost = externalRabbitHost;
            if (int.TryParse(Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_PORT"), out var port))
            {
                RabbitMqPort = port;
            }
            RabbitMqUser = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_USER") ?? "catcafe";
            RabbitMqPassword = Environment.GetEnvironmentVariable("CATCAFE_TEST_RABBITMQ_PASSWORD") ?? "catcafe_pass";
        }
        else
        {
            _rabbitMqContainer = new RabbitMqBuilder("rabbitmq:3.13-management-alpine")
                .WithUsername(RabbitMqUser)
                .WithPassword(RabbitMqPassword)
                .Build();

            await _rabbitMqContainer.StartAsync();
            var uri = new Uri(_rabbitMqContainer.GetConnectionString());
            RabbitMqHost = uri.Host;
            RabbitMqPort = uri.Port;
        }

        await EnsureDeadLetterTopologyAsync();

        _publisherBus = Bus.Factory.CreateUsingRabbitMq(cfg =>
        {
            cfg.Host(RabbitMqHost, (ushort)RabbitMqPort, "/", h =>
            {
                h.Username(RabbitMqUser);
                h.Password(RabbitMqPassword);
            });

            cfg.Message<CatTrajectoryChangedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatTrajectoryChangedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatActionChangedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatActionChangedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatStateUpdatedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatStateUpdatedIntegrationEvent>(p => p.ExchangeType = "topic");

            cfg.Message<CatDiedIntegrationEvent>(m => m.SetEntityName("catcafe.events"));
            cfg.Publish<CatDiedIntegrationEvent>(p => p.ExchangeType = "topic");
        });

        await _publisherBus.StartAsync();
    }

    public Task PublishToExchangeAsync<T>(T message, string routingKey) where T : class
    {
        return _publisherBus!.Publish(message, ctx => ctx.SetRoutingKey(routingKey));
    }

    private async Task EnsureDeadLetterTopologyAsync()
    {
        var factory = new ConnectionFactory
        {
            HostName = RabbitMqHost,
            Port = RabbitMqPort,
            UserName = RabbitMqUser,
            Password = RabbitMqPassword
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.ExchangeDeclareAsync("catcafe.events.dlx", ExchangeType.Direct, durable: true, autoDelete: false);

        var dlqArgs = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };
        await channel.QueueDeclareAsync("catcafe-server.events.dlq", durable: true, exclusive: false, autoDelete: false, arguments: dlqArgs);
        await channel.QueueBindAsync("catcafe-server.events.dlq", "catcafe.events.dlx", "catcafe-server.events");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", PostgresConnectionString);
        builder.UseSetting("RabbitMq:HostName", RabbitMqHost);
        builder.UseSetting("RabbitMq:Port", RabbitMqPort.ToString());
        builder.UseSetting("RabbitMq:UserName", RabbitMqUser);
        builder.UseSetting("RabbitMq:Password", RabbitMqPassword);
        builder.UseSetting("RabbitMq:VirtualHost", "/");
        builder.UseSetting("RabbitMq:ExchangeName", "catcafe.events");
        builder.UseSetting("RabbitMq:ServerQueueName", "catcafe-server.events");
        builder.UseSetting("Jwt:SecretKey", "CatCafeSuperSecretKeyForJwtSigning1234567890!");
        builder.UseSetting("Jwt:Issuer", "CatCafeServer");
        builder.UseSetting("Jwt:Audience", "CatCafeClient");
        builder.UseSetting("InternalAuth:ApiKey", "test-internal-sync-key");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = PostgresConnectionString,
                ["RabbitMq:HostName"] = RabbitMqHost,
                ["RabbitMq:Port"] = RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = RabbitMqUser,
                ["RabbitMq:Password"] = RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:ServerQueueName"] = "catcafe-server.events",
                ["Jwt:SecretKey"] = "CatCafeSuperSecretKeyForJwtSigning1234567890!",
                ["Jwt:Issuer"] = "CatCafeServer",
                ["Jwt:Audience"] = "CatCafeClient",
                ["InternalAuth:ApiKey"] = "test-internal-sync-key"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.Configure<MassTransitHostOptions>(options =>
            {
                options.WaitUntilStarted = true;
            });

            services.Configure<HealthCheckServiceOptions>(options =>
            {
                var externalChecks = options.Registrations
                    .Where(r => r.Name is "postgresql" or "rabbitmq")
                    .ToList();

                foreach (var check in externalChecks)
                {
                    options.Registrations.Remove(check);
                }
            });
        });
    }

    public HttpClient CreateAuthenticatedClient(Guid userId, string email = "testuser@example.com", string username = "testuser")
    {
        var client = CreateClient();
        var tokenService = Services.GetRequiredService<ITokenService>();
        var token = tokenService.GenerateToken(userId, email, username);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public new async Task DisposeAsync()
    {
        if (_publisherBus != null)
        {
            await _publisherBus.StopAsync();
        }

        await base.DisposeAsync();

        if (_rabbitMqContainer != null)
        {
            await _rabbitMqContainer.DisposeAsync();
        }

        if (_postgresContainer != null)
        {
            await _postgresContainer.DisposeAsync();
        }
    }
}
