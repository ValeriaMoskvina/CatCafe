using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Infrastructure.Broadcasting;
using CatCafe.Server.Infrastructure.Configuration;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        var rabbitMqOptions = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? configuration.GetConnectionString("Postgres");

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<CatCafeDbContext>(options => options.UseNpgsql(connectionString));
        }
        else
        {
            services.AddDbContext<CatCafeDbContext>(options => options.UseInMemoryDatabase("CatCafeInMemory"));
        }

        services.AddScoped<ICatRepository, CatRepository>();
        services.AddSignalR();
        services.AddScoped<ICatEventsBroadcaster, SignalRCatEventsBroadcaster>();

        services.AddMassTransit(x =>
        {
            x.AddEntityFrameworkOutbox<CatCafeDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });

            x.AddConsumer<CatTrajectoryChangedConsumer>();
            x.AddConsumer<CatActionChangedConsumer>();
            x.AddConsumer<CatStateUpdatedConsumer>();
            x.AddConsumer<CatDiedConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMqOptions.HostName, (ushort)rabbitMqOptions.Port, rabbitMqOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMqOptions.UserName);
                    h.Password(rabbitMqOptions.Password);
                });

                cfg.ReceiveEndpoint(rabbitMqOptions.ServerQueueName, e =>
                {
                    e.ConfigureConsumeTopology = false;
                    e.SetQuorumQueue();
                    e.SetQueueArgument("x-dead-letter-exchange", "catcafe.events.dlx");
                    e.SetQueueArgument("x-delivery-limit", 5);

                    e.Bind(rabbitMqOptions.ExchangeName, s =>
                    {
                        s.RoutingKey = "cat.movement.*";
                        s.ExchangeType = "topic";
                    });
                    e.Bind(rabbitMqOptions.ExchangeName, s =>
                    {
                        s.RoutingKey = "cat.state.*";
                        s.ExchangeType = "topic";
                    });
                    e.Bind(rabbitMqOptions.ExchangeName, s =>
                    {
                        s.RoutingKey = "cat.died";
                        s.ExchangeType = "topic";
                    });

                    e.ConfigureConsumer<CatTrajectoryChangedConsumer>(context);
                    e.ConfigureConsumer<CatActionChangedConsumer>(context);
                    e.ConfigureConsumer<CatStateUpdatedConsumer>(context);
                    e.ConfigureConsumer<CatDiedConsumer>(context);
                });

                cfg.Message<CatCreatedIntegrationEvent>(m => m.SetEntityName(rabbitMqOptions.ExchangeName));
                cfg.Publish<CatCreatedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatCreatedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatCreated));

                cfg.Message<CatFedIntegrationEvent>(m => m.SetEntityName(rabbitMqOptions.ExchangeName));
                cfg.Publish<CatFedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatFedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatFed));

                cfg.Message<CatPettedIntegrationEvent>(m => m.SetEntityName(rabbitMqOptions.ExchangeName));
                cfg.Publish<CatPettedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatPettedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatPetted));
            });
        });

        return services;
    }
}
