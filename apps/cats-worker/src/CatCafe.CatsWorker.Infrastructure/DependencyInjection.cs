using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Infrastructure.Configuration;
using CatCafe.CatsWorker.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.CatsWorker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.Configure<VitalsEngineOptions>(configuration.GetSection(VitalsEngineOptions.SectionName));

        services.AddSingleton<ICatVitalsPublisher, RabbitMqVitalsPublisher>();
        services.AddHostedService<RabbitMqVitalsConsumer>();

        return services;
    }
}
