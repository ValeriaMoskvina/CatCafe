using CatCafe.CatsWorker.Application.Ports;
using CatCafe.CatsWorker.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.CatsWorker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IVitalsEngine, VitalsEngine>();
        return services;
    }
}
