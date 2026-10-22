using CatCafe.CatsBrain.Application.Ports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Host;

/// <summary>
/// Фоновый сервис периодического тикера симуляции (Dead Reckoning + Encounter Detection).
/// Запускает Tick каждые 500 мс.
/// </summary>
public class SimulationHostedService : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(500);

    private readonly ISimulationEngine _simulationEngine;
    private readonly ILogger<SimulationHostedService> _logger;

    public SimulationHostedService(
        ISimulationEngine simulationEngine,
        ILogger<SimulationHostedService> logger)
    {
        _simulationEngine = simulationEngine;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Запуск таймера симуляции Cat-Brain с интервалом {IntervalMs} мс", TickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(TickInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // TODO: Вызывать _simulationEngine.TickAsync(DateTimeOffset.UtcNow, stoppingToken)
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка выполнения тика симуляции кошек");
            }
        }

        _logger.LogInformation("Таймер симуляции Cat-Brain остановлен");
    }
}
