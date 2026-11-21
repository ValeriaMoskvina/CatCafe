using System.Diagnostics;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Host;

public class VitalsHostedService : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly IVitalsEngine _vitalsEngine;
    private readonly ILogger<VitalsHostedService> _logger;

    public VitalsHostedService(
        IVitalsEngine vitalsEngine,
        ILogger<VitalsHostedService> logger)
    {
        _vitalsEngine = vitalsEngine;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Vitals degradation timer started with interval {IntervalMs} ms", TickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(TickInterval);
        var lastTickTime = DateTimeOffset.UtcNow;

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = DateTimeOffset.UtcNow;
            var deltaTime = now - lastTickTime;
            lastTickTime = now;

            var stopwatch = Stopwatch.StartNew();
            string status = "success";

            try
            {
                await _vitalsEngine.TickAsync(deltaTime, now, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                status = "error";
                _logger.LogError(ex, "Error while ticking cat vitals");
            }
            finally
            {
                stopwatch.Stop();
                CatCafeMetrics.BackgroundTaskDurationSeconds
                    .WithLabels("vitals_tick", status)
                    .Observe(stopwatch.Elapsed.TotalSeconds);
            }
        }

        _logger.LogInformation("Vitals degradation timer stopped");
    }
}
