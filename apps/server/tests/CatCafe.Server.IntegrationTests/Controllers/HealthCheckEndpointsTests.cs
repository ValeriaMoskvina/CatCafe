using System.Net;
using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Controllers;

public class HealthCheckEndpointsTests : IClassFixture<CatCafeWebApplicationFactory>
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
}
