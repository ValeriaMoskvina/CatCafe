using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Host.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Host;

public class SimulationHostedService : BackgroundService
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly ILogger<SimulationHostedService> _logger;
    private readonly TimeSpan _tickInterval;

    public SimulationHostedService(
        ISimulationEngine simulationEngine,
        IOptions<SimulationOptions> options,
        ILogger<SimulationHostedService> logger)
    {
        _simulationEngine = simulationEngine;
        _logger = logger;

        var intervalMs = options.Value?.TickIntervalMs > 0 ? options.Value.TickIntervalMs : 500;
        _tickInterval = TimeSpan.FromMilliseconds(intervalMs);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Simulation timer started with interval {IntervalMs} ms", _tickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(_tickInterval);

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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulation tick error");
            }
        }

        _logger.LogInformation("Simulation timer stopped");
    }
}
