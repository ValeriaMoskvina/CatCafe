using System.Net;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

[Collection("ServerIntegration")]
public class HealthCheckEndpointsTests
{
    private readonly CatCafeWebApplicationFactory _factory;

    public HealthCheckEndpointsTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHealthLive_ReturnsOk_WithHealthyStatus()
    {

        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Healthy");
    }

    [Fact]
    public async Task GetHealthReady_ReturnsOk_WithHealthyStatus()
    {

        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Healthy");
    }

    [Fact]
    public async Task WhenReadyDependencyFails_HealthReadyReturns503_AndHealthLiveRemains200()
    {
        using var unhealthyFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddCheck(
                        "failing-dependency",
                        () => HealthCheckResult.Unhealthy("Simulated PostgreSQL/RabbitMQ outage"),
                        tags: new[] { "ready" });
            });
        });

        var client = unhealthyFactory.CreateClient();

        var liveResponse = await client.GetAsync("/health/live");
        liveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await liveResponse.Content.ReadAsStringAsync()).Should().Be("Healthy");

        var readyResponse = await client.GetAsync("/health/ready");
        readyResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await readyResponse.Content.ReadAsStringAsync()).Should().Be("Unhealthy");
    }

    
    [Fact]
    public async Task WhenReadyCheckFails_LiveRemainsHealthy_AndReadyReturnsServiceUnavailable()
    {
        var customizedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddCheck("simulated-broker", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Simulated broker failure"), tags: new[] { "ready" });
            });
        });

        var client = customizedFactory.CreateClient();

        var liveResponse = await client.GetAsync("/health/live");
        liveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var liveContent = await liveResponse.Content.ReadAsStringAsync();
        liveContent.Should().Be("Healthy");

        var readyResponse = await client.GetAsync("/health/ready");
        readyResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var readyContent = await readyResponse.Content.ReadAsStringAsync();
        readyContent.Should().Be("Unhealthy");
    }
}
