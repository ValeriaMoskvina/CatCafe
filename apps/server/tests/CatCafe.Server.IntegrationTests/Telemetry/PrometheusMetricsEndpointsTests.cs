using System.Net;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Telemetry;

public class PrometheusMetricsEndpointsTests : IClassFixture<CatCafeWebApplicationFactory>
{
    private readonly CatCafeWebApplicationFactory _factory;

    public PrometheusMetricsEndpointsTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetMetrics_ReturnsOk_WithPrometheusTextFormat()
    {
        var client = _factory.CreateClient();

        await client.GetAsync("/health/live");

        var response = await client.GetAsync("/metrics");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Contain("text/plain");

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("http_request_duration_seconds");
        content.Should().Contain("http_requests_total");
        content.Should().Contain("tasks_pending");
    }
}
