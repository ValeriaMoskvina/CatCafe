using CatCafe.CatsWorker.Application.Ports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Host;

/// <summary>
/// Фоновый сервис периодического пересчета витальных показателей кошек (голод, счастье, здоровье).
/// Запускает цикл пересчета каждую секунду.
/// </summary>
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
        _logger.LogInformation("Запуск таймера деградации виталов Cat-Worker с интервалом {IntervalMs} мс", TickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(TickInterval);
        DateTimeOffset lastTickTime = DateTimeOffset.UtcNow;

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            TimeSpan deltaTime = now - lastTickTime;
            lastTickTime = now;

            try
            {
                // TODO: Вызывать _vitalsEngine.TickAsync(deltaTime, now, stoppingToken)
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка выполнения тика пересчета виталов кошек");
            }
        }

        _logger.LogInformation("Таймер деградации виталов Cat-Worker остановлен");
    }
}
