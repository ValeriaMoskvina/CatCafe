using CatCafe.Server.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Telemetry;

public class OpenTelemetryRegistrationTests : IClassFixture<CatCafeWebApplicationFactory>
{
    private readonly CatCafeWebApplicationFactory _factory;

    public OpenTelemetryRegistrationTests(CatCafeWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void TracerProvider_ShouldBeRegisteredInDependencyInjection()
    {
        using var scope = _factory.Services.CreateScope();
        var tracerProvider = scope.ServiceProvider.GetService<TracerProvider>();

        tracerProvider.Should().NotBeNull("OpenTelemetry TracerProvider must be registered in DI container");
    }
}
