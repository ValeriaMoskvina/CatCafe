using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Maps.Repositories;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Messaging;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using CatCafe.Server.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? connectionString = null)
    {
        services.AddSingleton<OutboxSaveChangesInterceptor>();

        services.AddDbContext<CatCafeDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
            if (!string.IsNullOrEmpty(connectionString))
            {
                options.UseNpgsql(connectionString);
            }
            options.AddInterceptors(interceptor);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICatRepository, CatRepository>();
        services.AddScoped<IMapRepository, MapRepository>();

        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddHostedService<OutboxProcessorBackgroundService>();

        return services;
    }
}

