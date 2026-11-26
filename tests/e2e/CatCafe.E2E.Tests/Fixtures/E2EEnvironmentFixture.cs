using CatCafe.CatsBrain.Application;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure;
using CatCafe.CatsWorker.Application;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Xunit;

namespace CatCafe.E2E.Tests.Fixtures;

public sealed class E2EServerFactory : WebApplicationFactory<Program>
{
    private readonly string _postgresConnectionString;
    private readonly string _rabbitHost;
    private readonly int _rabbitPort;
    private readonly string _rabbitUser;
    private readonly string _rabbitPassword;

    public E2EServerFactory(
        string postgresConnectionString,
        string rabbitHost,
        int rabbitPort,
        string rabbitUser,
        string rabbitPassword)
    {
        _postgresConnectionString = postgresConnectionString;
        _rabbitHost = rabbitHost;
        _rabbitPort = rabbitPort;
        _rabbitUser = rabbitUser;
        _rabbitPassword = rabbitPassword;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgresConnectionString);
        builder.UseSetting("RabbitMq:HostName", _rabbitHost);
        builder.UseSetting("RabbitMq:Port", _rabbitPort.ToString());
        builder.UseSetting("RabbitMq:UserName", _rabbitUser);
        builder.UseSetting("RabbitMq:Password", _rabbitPassword);
        builder.UseSetting("RabbitMq:VirtualHost", "/");
        builder.UseSetting("RabbitMq:ExchangeName", "catcafe.events");
        builder.UseSetting("RabbitMq:ServerQueueName", "catcafe-server.events");
        builder.UseSetting("Jwt:SecretKey", "CatCafeSuperSecretKeyForJwtSigning1234567890!");
        builder.UseSetting("Jwt:Issuer", "CatCafeServer");
        builder.UseSetting("Jwt:Audience", "CatCafeClient");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgresConnectionString,
                ["RabbitMq:HostName"] = _rabbitHost,
                ["RabbitMq:Port"] = _rabbitPort.ToString(),
                ["RabbitMq:UserName"] = _rabbitUser,
                ["RabbitMq:Password"] = _rabbitPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:ServerQueueName"] = "catcafe-server.events",
                ["Jwt:SecretKey"] = "CatCafeSuperSecretKeyForJwtSigning1234567890!",
                ["Jwt:Issuer"] = "CatCafeServer",
                ["Jwt:Audience"] = "CatCafeClient"
            });
        });
    }
}

public sealed class E2EEnvironmentFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;
    private RabbitMqContainer? _rabbitMqContainer;
    private CancellationTokenSource? _backgroundLoopsCts;
    private Task? _simulationLoopTask;
    private Task? _vitalsLoopTask;

    public string PostgresConnectionString { get; private set; } = string.Empty;
    public string RabbitMqHost { get; private set; } = "localhost";
    public int RabbitMqPort { get; private set; } = 5672;
    public string RabbitMqUser { get; private set; } = "catcafe";
    public string RabbitMqPassword { get; private set; } = "catcafe_pass";

    public E2EServerFactory ServerFactory { get; private set; } = null!;
    public ServiceProvider BrainProvider { get; private set; } = null!;
    public ServiceProvider WorkerProvider { get; private set; } = null!;

    public ISimulationEngine SimulationEngine => BrainProvider.GetRequiredService<ISimulationEngine>();
    public IVitalsEngine VitalsEngine => WorkerProvider.GetRequiredService<IVitalsEngine>();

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
                .WithDatabase("catcafe_e2e")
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

        ServerFactory = new E2EServerFactory(
            PostgresConnectionString,
            RabbitMqHost,
            RabbitMqPort,
            RabbitMqUser,
            RabbitMqPassword);
        _ = ServerFactory.CreateClient();

        var brainConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = RabbitMqHost,
                ["RabbitMq:Port"] = RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = RabbitMqUser,
                ["RabbitMq:Password"] = RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = "cats-brain.events"
            })
            .Build();

        var brainServices = new ServiceCollection();
        brainServices.AddLogging();
        CatCafe.CatsBrain.Application.DependencyInjection.AddApplication(brainServices);
        CatCafe.CatsBrain.Infrastructure.DependencyInjection.AddInfrastructure(brainServices, brainConfig);
        BrainProvider = brainServices.BuildServiceProvider(true);
        await BrainProvider.GetRequiredService<IBusControl>().StartAsync();

        var workerConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = RabbitMqHost,
                ["RabbitMq:Port"] = RabbitMqPort.ToString(),
                ["RabbitMq:UserName"] = RabbitMqUser,
                ["RabbitMq:Password"] = RabbitMqPassword,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = "cats-worker.events"
            })
            .Build();

        var workerServices = new ServiceCollection();
        workerServices.AddLogging();
        CatCafe.CatsWorker.Application.DependencyInjection.AddApplication(workerServices);
        CatCafe.CatsWorker.Infrastructure.DependencyInjection.AddInfrastructure(workerServices, workerConfig);
        WorkerProvider = workerServices.BuildServiceProvider(true);
        await WorkerProvider.GetRequiredService<IBusControl>().StartAsync();

        _backgroundLoopsCts = new CancellationTokenSource();
        var loopToken = _backgroundLoopsCts.Token;

        _simulationLoopTask = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
            while (!loopToken.IsCancellationRequested && await timer.WaitForNextTickAsync(loopToken))
            {
                try
                {
                    await SimulationEngine.TickAsync(DateTimeOffset.UtcNow, loopToken);
                }
                catch (OperationCanceledException) when (loopToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }, loopToken);

        _vitalsLoopTask = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            var lastTick = DateTimeOffset.UtcNow;
            while (!loopToken.IsCancellationRequested && await timer.WaitForNextTickAsync(loopToken))
            {
                try
                {
                    var now = DateTimeOffset.UtcNow;
                    await VitalsEngine.TickAsync(now - lastTick, now, loopToken);
                    lastTick = now;
                }
                catch (OperationCanceledException) when (loopToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }, loopToken);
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
        foreach (var queue in new[] { "catcafe-server.events", "cats-brain.events", "cats-worker.events" })
        {
            var dlq = $"{queue}.dlq";
            await channel.QueueDeclareAsync(dlq, durable: true, exclusive: false, autoDelete: false, arguments: dlqArgs);
            await channel.QueueBindAsync(dlq, "catcafe.events.dlx", queue);
        }
    }

    public HubConnection CreateSignalRConnection(string jwtToken)
    {
        var hubUri = new Uri(ServerFactory.Server.BaseAddress, "/hubs/cafe");
        return new HubConnectionBuilder()
            .WithUrl(hubUri, options =>
            {
                options.HttpMessageHandlerFactory = _ => ServerFactory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(jwtToken);
            })
            .Build();
    }

    public async Task DisposeAsync()
    {
        if (_backgroundLoopsCts != null)
        {
            await _backgroundLoopsCts.CancelAsync();
            var loopTasks = new[] { _simulationLoopTask, _vitalsLoopTask }.Where(t => t != null).Cast<Task>().ToArray();
            if (loopTasks.Length > 0)
            {
                try
                {
                    await Task.WhenAll(loopTasks);
                }
                catch (OperationCanceledException)
                {
                }
            }
            _backgroundLoopsCts.Dispose();
        }

        if (WorkerProvider != null)
        {
            await WorkerProvider.GetRequiredService<IBusControl>().StopAsync();
            await WorkerProvider.DisposeAsync();
        }

        if (BrainProvider != null)
        {
            await BrainProvider.GetRequiredService<IBusControl>().StopAsync();
            await BrainProvider.DisposeAsync();
        }

        if (ServerFactory != null)
        {
            await ServerFactory.DisposeAsync();
        }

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

[CollectionDefinition("E2E")]
public sealed class E2ECollection : ICollectionFixture<E2EEnvironmentFixture>
{
}
