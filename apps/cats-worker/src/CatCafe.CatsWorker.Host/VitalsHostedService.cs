using System.Diagnostics;
using CatCafe.CatsWorker.Application.Ports;
using CatCafe.Contracts;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsWorker.Host;

public class VitalsHostedService : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly IVitalsEngine _vitalsEngine;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VitalsHostedService> _logger;

    public VitalsHostedService(
        IVitalsEngine vitalsEngine,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<VitalsHostedService> logger)
    {
        _vitalsEngine = vitalsEngine;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Vitals degradation timer started with interval {IntervalMs} ms", TickInterval.TotalMilliseconds);

        await RequestSyncCatsAsync(stoppingToken);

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

    private async Task RequestSyncCatsAsync(CancellationToken stoppingToken)
    {
        var serverUrl = _configuration["Server:BaseUrl"]
            ?? _configuration["ServerUrl"]
            ?? "http://localhost:8080";
        var syncUri = new Uri($"{serverUrl.TrimEnd('/')}/api/v1/cafe/sync-cats");

        try
        {
            using var client = _httpClientFactory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, syncUri);

            var syncKey = _configuration[InternalApiDefaults.SyncKeyConfigurationKey];
            if (string.IsNullOrWhiteSpace(syncKey))
            {
                _logger.LogWarning("{ConfigKey} is not configured; sync-cats request will be rejected by the server.", InternalApiDefaults.SyncKeyConfigurationKey);
            }
            else
            {
                request.Headers.Add(InternalApiDefaults.HeaderName, syncKey);
            }

            using var response = await client.SendAsync(request, stoppingToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully requested sync-cats from {SyncUri}", syncUri);
            }
            else
            {
                _logger.LogWarning("sync-cats request to {SyncUri} returned status {StatusCode}", syncUri, response.StatusCode);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Остановка сервиса при завершении приложения.
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to request sync-cats from {SyncUri} on startup", syncUri);
        }
    }
}
