using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure.Configuration;
using CatCafe.CatsBrain.Infrastructure.Messaging;
using CatCafe.CatsBrain.Infrastructure.Messaging.Consumers;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.Username) && !string.IsNullOrWhiteSpace(o.Password),
                "RabbitMq:UserName and RabbitMq:Password must be configured.")
            .ValidateOnStart();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<CatCreatedBrainConsumer>();
            x.AddConsumer<CatFedBrainConsumer>();
            x.AddConsumer<CatPettedBrainConsumer>();
            x.AddConsumer<CatDiedBrainConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                var options = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

                cfg.Host(options.Host, (ushort)options.Port, options.VirtualHost, h =>
                {
                    h.Username(options.Username);
                    h.Password(options.Password);
                });

                cfg.UseConsumeFilter(typeof(CorrelationIdConsumeFilter<>), context);
                cfg.UsePublishFilter(typeof(CorrelationIdPublishFilter<>), context);

                cfg.Message<CatTrajectoryChangedIntegrationEvent>(m => m.SetEntityName(options.ExchangeName));
                cfg.Publish<CatTrajectoryChangedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatTrajectoryChangedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatTrajectoryChanged));

                cfg.Message<CatActionChangedIntegrationEvent>(m => m.SetEntityName(options.ExchangeName));
                cfg.Publish<CatActionChangedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatActionChangedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatActionChanged));

                cfg.Message<CatVitalsEffectIntegrationEvent>(m => m.SetEntityName(options.ExchangeName));
                cfg.Publish<CatVitalsEffectIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatVitalsEffectIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatVitalsEffect));

                cfg.ReceiveEndpoint(options.QueueName, e =>
                {
                    e.ConnectReceiveEndpointObserver(context.GetRequiredService<RabbitMqEndpointLoggingObserver>());
                    e.ConfigureConsumeTopology = false;
                    e.SetQuorumQueue();
                    e.SetQueueArgument("x-dead-letter-exchange", "catcafe.events.dlx");
                    e.SetQueueArgument("x-dead-letter-routing-key", options.QueueName);
                    e.SetQueueArgument("x-delivery-limit", 5);

                    e.UseMessageRetry(r => r.Intervals(
                        TimeSpan.FromMilliseconds(150),
                        TimeSpan.FromMilliseconds(350),
                        TimeSpan.FromMilliseconds(750)));
                    e.RethrowFaultedMessages();

                    e.Bind(options.ExchangeName, s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = EventRoutingKeys.CatCreated;
                    });

                    e.Bind(options.ExchangeName, s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = "cat.interaction.*";
                    });

                    e.Bind(options.ExchangeName, s =>
                    {
                        s.ExchangeType = "topic";
                        s.RoutingKey = EventRoutingKeys.CatDied;
                    });

                    e.ConfigureConsumer<CatCreatedBrainConsumer>(context);
                    e.ConfigureConsumer<CatFedBrainConsumer>(context);
                    e.ConfigureConsumer<CatPettedBrainConsumer>(context);
                    e.ConfigureConsumer<CatDiedBrainConsumer>(context);
                });
            });
        });

        services.AddSingleton<RabbitMqEndpointLoggingObserver>();
        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();

        return services;
    }
}
