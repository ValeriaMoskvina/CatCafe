using System.Diagnostics;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Host.Configuration;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatCafe.CatsBrain.Host;

public class SimulationHostedService : BackgroundService
{
    private static readonly ActivitySource ActivitySource = new("CatCafe.CatsBrain");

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
            using var activity = ActivitySource.StartActivity("Simulation.Tick", ActivityKind.Internal);
            activity?.SetTag("task.name", "simulation_tick");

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
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                activity?.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
                {
                    ["exception.type"] = ex.GetType().FullName ?? ex.GetType().Name,
                    ["exception.message"] = ex.Message
                }));
                _logger.LogError(ex, "Simulation tick error");
            }
            finally
            {
                stopwatch.Stop();
                activity?.SetTag("task.status", status);
                CatCafeMetrics.BackgroundTaskDurationSeconds
                    .WithLabels("simulation_tick", status)
                    .Observe(stopwatch.Elapsed.TotalSeconds);
            }
        }

        _logger.LogInformation("Simulation timer stopped");
    }

    private async Task RequestCatSyncAsync(CancellationToken stoppingToken)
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
            foreach (var baseUrl in candidateUrls)
            {
                if (stoppingToken.IsCancellationRequested) return;

                try
                {
                    var endpoint = $"{baseUrl}/api/v1/cafe/sync-cats";
                    using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    if (!string.IsNullOrWhiteSpace(internalApiKey))
                    {
                        request.Headers.Add("X-Internal-Api-Key", internalApiKey);
                    }

                    var response = await client.SendAsync(request, stoppingToken);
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
