using CatCafe.Server.Infrastructure;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CatCafe.Server.UnitTests.Messaging;

public class MassTransitOutboxConfigurationTests
{
    [Fact]
    public void CatCafeDbContext_ModelCreating_ConfiguresDedicatedOutbox_WithoutUnusedMassTransitEntities()
    {
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseNpgsql("Host=localhost;Database=catcafe_model_test;Username=postgres;Password=postgres")
            .Options;

        using var dbContext = new CatCafeDbContext(options);
        var model = dbContext.Model;

        model.FindEntityType(typeof(CatCafe.Server.Infrastructure.Persistence.Outbox.OutboxMessage)).Should().NotBeNull();
        model.FindEntityType("MassTransit.EntityFrameworkCoreIntegration.OutboxMessage").Should().BeNull();
        model.FindEntityType("MassTransit.EntityFrameworkCoreIntegration.OutboxState").Should().BeNull();
        model.FindEntityType("MassTransit.EntityFrameworkCoreIntegration.InboxState").Should().BeNull();
    }

    [Fact]
    public void AddInfrastructure_RegistersMassTransitAndConsumers()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=catcafe_di_test;Username=postgres;Password=postgres",
                ["RabbitMq:HostName"] = "localhost",
                ["RabbitMq:Port"] = "5672",
                ["RabbitMq:UserName"] = "guest",
                ["RabbitMq:Password"] = "guest",
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:ServerQueueName"] = "catcafe-server.events"
            })
            .Build();

        services.AddLogging();
        services.AddInfrastructure(configuration);

        var serviceProvider = services.BuildServiceProvider();

        serviceProvider.GetService<CatTrajectoryChangedConsumer>().Should().NotBeNull();
        serviceProvider.GetService<CatActionChangedConsumer>().Should().NotBeNull();
        serviceProvider.GetService<CatStateUpdatedConsumer>().Should().NotBeNull();
        serviceProvider.GetService<CatDiedConsumer>().Should().NotBeNull();
        serviceProvider.GetService<IBusControl>().Should().NotBeNull();
    }

    [Fact]
    public void AddInfrastructure_WhenRabbitMqCredentialsMissing_FailsOptionsValidation()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=catcafe_di_test;Username=postgres;Password=postgres",
                ["RabbitMq:HostName"] = "localhost"
            })
            .Build();

        services.AddLogging();
        services.AddInfrastructure(configuration);

        using var serviceProvider = services.BuildServiceProvider();
        var act = () => serviceProvider.GetRequiredService<IOptions<CatCafe.Server.Infrastructure.Configuration.RabbitMqOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }
}
