using System.Net.Http.Headers;
using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace CatCafe.Server.IntegrationTests.Fixtures;

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var externalConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(externalConnectionString))
        {
            ConnectionString = externalConnectionString;
            return;
        }

        _container = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("catcafe_integration_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();
    }

    public async Task DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }
}

public sealed class PostgresWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly Action<IServiceCollection>? _configureTestServices;

    public PostgresWebApplicationFactory(
        string connectionString,
        Action<IServiceCollection>? configureTestServices = null)
    {
        _connectionString = connectionString;
        _configureTestServices = configureTestServices;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Jwt:SecretKey", "CatCafeSuperSecretKeyForJwtSigning1234567890!");
        builder.UseSetting("Jwt:Issuer", "CatCafeServer");
        builder.UseSetting("Jwt:Audience", "CatCafeClient");
        builder.UseSetting("RabbitMq:UserName", "test_rmq");
        builder.UseSetting("RabbitMq:Password", "test_rmq");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["Jwt:SecretKey"] = "CatCafeSuperSecretKeyForJwtSigning1234567890!",
                ["Jwt:Issuer"] = "CatCafeServer",
                ["Jwt:Audience"] = "CatCafeClient",
                ["RabbitMq:UserName"] = "test_rmq",
                ["RabbitMq:Password"] = "test_rmq"
            });
        });

        builder.ConfigureServices(services =>
        {
            var outboxServices = services
                .Where(d => d.ImplementationType == typeof(OutboxProcessorBackgroundService))
                .ToList();

            foreach (var descriptor in outboxServices)
            {
                services.Remove(descriptor);
            }

            var massTransitDescriptors = services.Where(d =>
                (d.ServiceType.Namespace != null && d.ServiceType.Namespace.StartsWith("MassTransit", StringComparison.OrdinalIgnoreCase)) ||
                (d.ImplementationType?.Namespace != null && d.ImplementationType.Namespace.StartsWith("MassTransit", StringComparison.OrdinalIgnoreCase)) ||
                (d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService) &&
                 (d.ImplementationType?.FullName?.Contains("MassTransit") == true ||
                  d.ImplementationFactory?.Method.ReturnType.FullName?.Contains("MassTransit") == true))).ToList();

            foreach (var descriptor in massTransitDescriptors)
            {
                services.Remove(descriptor);
            }

            services.AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatTrajectoryChangedConsumer>();
                x.AddConsumer<CatActionChangedConsumer>();
                x.AddConsumer<CatStateUpdatedConsumer>();
                x.AddConsumer<CatDiedConsumer>();
            });

            _configureTestServices?.Invoke(services);
        });
    }

    public HttpClient CreateAuthenticatedClient(Guid userId, string email = "pguser@catcafe.local", string username = "pguser")
    {
        var client = CreateClient();
        var tokenService = Services.GetRequiredService<ITokenService>();
        var token = tokenService.GenerateToken(userId, email, username);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
