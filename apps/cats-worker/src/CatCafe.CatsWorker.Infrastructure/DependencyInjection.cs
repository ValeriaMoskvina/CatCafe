using CatCafe.CatsWorker.Application.Configuration;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure.Configuration;
using CatCafe.CatsWorker.Infrastructure.Messaging;
using CatCafe.CatsWorker.Infrastructure.Messaging.Consumers;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsWorker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var rabbitSection = configuration.GetSection(RabbitMqOptions.SectionName);
        services.AddOptions<RabbitMqOptions>()
            .Bind(rabbitSection)
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.Username) && !string.IsNullOrWhiteSpace(o.Password),
                "RabbitMq:UserName and RabbitMq:Password must be configured.")
            .ValidateOnStart();
        services.Configure<VitalsEngineOptions>(configuration.GetSection(VitalsEngineOptions.SectionName));

        services.AddMassTransit(busConfig =>
        {
            busConfig.AddConsumer<CatCreatedConsumer>();
            busConfig.AddConsumer<CatVitalsEffectConsumer>();
            busConfig.AddConsumer<CatActionChangedConsumer>();
            busConfig.AddConsumer<CatFedConsumer>();
            busConfig.AddConsumer<CatPettedConsumer>();

            busConfig.UsingRabbitMq((context, cfg) =>
            {
                var rabbitOptions = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

                cfg.Host(rabbitOptions.Host, (ushort)rabbitOptions.Port, rabbitOptions.VirtualHost, h =>
                {
                    h.Username(rabbitOptions.Username);
                    h.Password(rabbitOptions.Password);
                });

                cfg.UseConsumeFilter(typeof(CorrelationIdConsumeFilter<>), context);
                cfg.UsePublishFilter(typeof(CorrelationIdPublishFilter<>), context);

                cfg.ReceiveEndpoint(rabbitOptions.QueueName, endpoint =>
                {
                    endpoint.ConnectReceiveEndpointObserver(context.GetRequiredService<RabbitMqEndpointLoggingObserver>());
                    endpoint.SetQuorumQueue();
                    endpoint.SetQueueArgument("x-delivery-limit", 5);
                    endpoint.SetQueueArgument("x-dead-letter-exchange", "catcafe.events.dlx");
                    endpoint.SetQueueArgument("x-dead-letter-routing-key", rabbitOptions.QueueName);

                    endpoint.UseMessageRetry(r => r.Intervals(
                        TimeSpan.FromMilliseconds(150),
                        TimeSpan.FromMilliseconds(350),
                        TimeSpan.FromMilliseconds(750)));
                    endpoint.RethrowFaultedMessages();

                    endpoint.ConfigureConsumeTopology = false;

                    endpoint.Bind(rabbitOptions.ExchangeName, b =>
                    {
                        b.RoutingKey = EventRoutingKeys.CatCreated;
                        b.ExchangeType = "topic";
                    });

                    endpoint.Bind(rabbitOptions.ExchangeName, b =>
                    {
                        b.RoutingKey = "cat.interaction.*";
                        b.ExchangeType = "topic";
                    });

                    endpoint.Bind(rabbitOptions.ExchangeName, b =>
                    {
                        b.RoutingKey = EventRoutingKeys.CatVitalsEffect;
                        b.ExchangeType = "topic";
                    });

                    endpoint.Bind(rabbitOptions.ExchangeName, b =>
                    {
                        b.RoutingKey = EventRoutingKeys.CatActionChanged;
                        b.ExchangeType = "topic";
                    });

                    endpoint.ConfigureConsumer<CatCreatedConsumer>(context);
                    endpoint.ConfigureConsumer<CatVitalsEffectConsumer>(context);
                    endpoint.ConfigureConsumer<CatActionChangedConsumer>(context);
                    endpoint.ConfigureConsumer<CatFedConsumer>(context);
                    endpoint.ConfigureConsumer<CatPettedConsumer>(context);
                });

                cfg.Message<CatStateUpdatedIntegrationEvent>(m => m.SetEntityName(rabbitOptions.ExchangeName));
                cfg.Publish<CatStateUpdatedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatStateUpdatedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatStateUpdated));

                cfg.Message<CatDiedIntegrationEvent>(m => m.SetEntityName(rabbitOptions.ExchangeName));
                cfg.Publish<CatDiedIntegrationEvent>(p => p.ExchangeType = "topic");
                cfg.Send<CatDiedIntegrationEvent>(s => s.UseRoutingKeyFormatter(_ => EventRoutingKeys.CatDied));
            });
        });

        services.AddSingleton<RabbitMqEndpointLoggingObserver>();
        services.AddSingleton<ICatVitalsPublisher, RabbitMqVitalsPublisher>();

        return services;
    }
}
