using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Infrastructure.Configuration;
using CatCafe.CatsBrain.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.CatsBrain.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));

        services.AddSingleton<ICatEventsPublisher, RabbitMqCatEventsPublisher>();
        services.AddHostedService<RabbitMqCatEventsConsumer>();

        return services;
    }
}
