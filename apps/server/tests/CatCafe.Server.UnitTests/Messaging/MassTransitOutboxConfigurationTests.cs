using CatCafe.Server.Infrastructure;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.UnitTests.Messaging;

public class MassTransitOutboxConfigurationTests
{
    [Fact]
    public void CatCafeDbContext_ModelCreating_ConfiguresOutboxAndInboxEntities()
    {
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new CatCafeDbContext(options);
        var model = dbContext.Model;

        model.FindEntityType(typeof(MassTransit.EntityFrameworkCoreIntegration.OutboxMessage)).Should().NotBeNull();
        model.FindEntityType(typeof(MassTransit.EntityFrameworkCoreIntegration.OutboxState)).Should().NotBeNull();
        model.FindEntityType(typeof(MassTransit.EntityFrameworkCoreIntegration.InboxState)).Should().NotBeNull();
    }

    [Fact]
    public void AddInfrastructure_RegistersMassTransitAndConsumers()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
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
}
