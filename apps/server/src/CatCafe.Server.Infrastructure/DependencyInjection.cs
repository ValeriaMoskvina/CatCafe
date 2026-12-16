using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Maps.Repositories;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Broadcasting;
using CatCafe.Server.Infrastructure.Configuration;
using CatCafe.Server.Infrastructure.Messaging;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using CatCafe.Server.Infrastructure.Repositories;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CatCafe.Server.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, string? connectionString = null)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.UserName) && !string.IsNullOrWhiteSpace(o.Password),
                "RabbitMq:UserName and RabbitMq:Password must be configured.")
            .ValidateOnStart();

        var dbConnectionString = connectionString
            ?? configuration.GetConnectionString("DefaultConnection")
            ?? configuration.GetConnectionString("Postgres");

        if (string.IsNullOrWhiteSpace(dbConnectionString))
        {
            throw new InvalidOperationException("PostgreSQL connection string 'DefaultConnection' is not configured.");
        }

        services.AddSingleton<OutboxSaveChangesInterceptor>();
        services.AddSignalR();

        services.AddDbContext<CatCafeDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
            options.UseNpgsql(dbConnectionString);
            options.AddInterceptors(interceptor);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICatRepository, CatRepository>();
        services.AddScoped<IMapRepository, MapRepository>();

        services.AddSingleton<RabbitMqEndpointLoggingObserver>();
        services.AddScoped<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddHostedService<OutboxProcessorBackgroundService>();

        services.AddScoped<ICatEventsBroadcaster, SignalRCatEventsBroadcaster>();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<CatTrajectoryChangedConsumer>();
            x.AddConsumer<CatActionChangedConsumer>();
            x.AddConsumer<CatStateUpdatedConsumer>();
            x.AddConsumer<CatDiedConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                var rabbitMqOptions = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

                cfg.Host(rabbitMqOptions.HostName, (ushort)rabbitMqOptions.Port, rabbitMqOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMqOptions.UserName);
                    h.Password(rabbitMqOptions.Password);
                });

                cfg.UseConsumeFilter(typeof(CorrelationIdConsumeFilter<>), context);
                cfg.UsePublishFilter(typeof(CorrelationIdPublishFilter<>), context);

                cfg.ReceiveEndpoint(rabbitMqOptions.ServerQueueName, e =>
                {
                    e.ConnectReceiveEndpointObserver(context.GetRequiredService<RabbitMqEndpointLoggingObserver>());
                    e.ConfigureConsumeTopology = false;
                    e.SetQuorumQueue();
                    e.SetQueueArgument("x-dead-letter-exchange", "catcafe.events.dlx");
                    e.SetQueueArgument("x-dead-letter-routing-key", rabbitMqOptions.ServerQueueName);
                    e.SetQueueArgument("x-delivery-limit", 5);

                    e.UseMessageRetry(r => r.Intervals(
                        TimeSpan.FromMilliseconds(150),
                        TimeSpan.FromMilliseconds(350),
                        TimeSpan.FromMilliseconds(750)));
                    e.RethrowFaultedMessages();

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
