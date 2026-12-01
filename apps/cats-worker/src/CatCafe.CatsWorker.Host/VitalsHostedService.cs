using System.Diagnostics;
using CatCafe.CatsWorker.Application.Ports;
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

        _ = Task.Run(() => RequestSyncCatsAsync(stoppingToken), stoppingToken);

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
        var configuredUrl = _configuration["ServerApi:BaseUrl"]
            ?? _configuration["Server:BaseUrl"]
            ?? _configuration["ServerUrl"]
            ?? _configuration["CatCafe:ServerUrl"];

        var candidateUrls = new List<string>();
        if (!string.IsNullOrWhiteSpace(configuredUrl))
        {
            candidateUrls.Add(configuredUrl.TrimEnd('/'));
        }

        candidateUrls.Add("http://catcafe-server");
        candidateUrls.Add("http://server");
        candidateUrls.Add("http://localhost");

        var internalApiKey = _configuration["InternalAuth:ApiKey"];
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);

        const int maxAttempts = 15;
        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            foreach (var baseUrl in candidateUrls.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    return;
                }

                var syncUri = new Uri($"{baseUrl}/api/v1/cafe/sync-cats");
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, syncUri);
                    if (!string.IsNullOrWhiteSpace(internalApiKey))
                    {
                        request.Headers.Add("X-Internal-Api-Key", internalApiKey);
                    }

                    using var response = await client.SendAsync(request, stoppingToken);
                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("Successfully requested sync-cats from {SyncUri}", syncUri);
                        return;
                    }

                    _logger.LogWarning("sync-cats request to {SyncUri} returned status {StatusCode}", syncUri, response.StatusCode);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to reach sync-cats endpoint {SyncUri} on attempt {Attempt}", syncUri, attempt);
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

        _logger.LogWarning("Failed to request sync-cats from server after {MaxAttempts} attempts", maxAttempts);
    }
}
