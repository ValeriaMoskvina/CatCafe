using CatCafe.CatsBrain.Application.Ports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Host;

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
        _logger.LogInformation("Simulation timer started with interval {IntervalMs} ms", TickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(TickInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _simulationEngine.TickAsync(DateTimeOffset.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (NotImplementedException)
            {
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulation tick error");
            }
        }

        _logger.LogInformation("Simulation timer stopped");
    }
}
