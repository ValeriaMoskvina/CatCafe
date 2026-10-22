using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.CatsBrain.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<ISimulationEngine, SimulationEngine>();
        return services;
    }
}
