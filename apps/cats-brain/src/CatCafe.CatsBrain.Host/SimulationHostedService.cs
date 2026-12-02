using System.Diagnostics;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Host.Configuration;
using CatCafe.Contracts;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Host;

public class SimulationHostedService : BackgroundService
{
    private readonly ISimulationEngine _simulationEngine;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SimulationHostedService> _logger;
    private readonly TimeSpan _tickInterval;

    public SimulationHostedService(
        ISimulationEngine simulationEngine,
        IOptions<SimulationOptions> options,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<SimulationHostedService> logger)
    {
        _simulationEngine = simulationEngine;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;

        var intervalMs = options.Value?.TickIntervalMs > 0 ? options.Value.TickIntervalMs : 500;
        _tickInterval = TimeSpan.FromMilliseconds(intervalMs);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _ = Task.Run(async () =>
        {
            await RequestCatSyncAsync(stoppingToken);
        }, stoppingToken);

        _logger.LogInformation("Simulation timer started with interval {IntervalMs} ms", _tickInterval.TotalMilliseconds);

        using var timer = new PeriodicTimer(_tickInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            var stopwatch = Stopwatch.StartNew();
            string status = "success";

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
                status = "error";
                _logger.LogError(ex, "Simulation tick error");
            }
            finally
            {
                stopwatch.Stop();
                CatCafeMetrics.BackgroundTaskDurationSeconds
                    .WithLabels("simulation_tick", status)
                    .Observe(stopwatch.Elapsed.TotalSeconds);
            }
        }

        _logger.LogInformation("Simulation timer stopped");
    }

    private async Task RequestCatSyncAsync(CancellationToken stoppingToken)
    {
        var configuredUrl = _configuration["ServerApi:BaseUrl"] ?? _configuration["CatCafe:ServerUrl"];
        var candidateUrls = new List<string>();

        if (!string.IsNullOrWhiteSpace(configuredUrl))
        {
            candidateUrls.Add(configuredUrl.TrimEnd('/'));
        }

        candidateUrls.Add("http://catcafe-server");
        candidateUrls.Add("http://server");
        candidateUrls.Add("http://localhost:80");
        candidateUrls.Add("http://localhost:8080");

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);

        var syncKey = _configuration[InternalApiDefaults.SyncKeyConfigurationKey];
        if (string.IsNullOrWhiteSpace(syncKey))
        {
            _logger.LogWarning("{ConfigKey} is not configured; sync-cats request will be rejected by the server.", InternalApiDefaults.SyncKeyConfigurationKey);
        }

        const int maxAttempts = 15;
        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            foreach (var baseUrl in candidateUrls)
            {
                if (stoppingToken.IsCancellationRequested) return;

                try
                {
                    var endpoint = $"{baseUrl}/api/v1/cafe/sync-cats";
                    using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    if (!string.IsNullOrWhiteSpace(syncKey))
                    {
                        request.Headers.Add(InternalApiDefaults.HeaderName, syncKey);
                    }

                    using var response = await client.SendAsync(request, stoppingToken);
                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("Successfully requested cat synchronization from {Endpoint}", endpoint);
                        return;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch
                {
                }
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }
}
