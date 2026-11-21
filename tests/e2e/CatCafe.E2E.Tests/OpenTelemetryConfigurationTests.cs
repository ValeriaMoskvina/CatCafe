using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Xunit;

namespace CatCafe.E2E.Tests;

public sealed class OpenTelemetryConfigurationTests
{
    [Theory]
    [InlineData("catcafe-server", "CatCafe.Server")]
    [InlineData("catcafe-cats-brain", "CatCafe.CatsBrain")]
    [InlineData("catcafe-cats-worker", "CatCafe.CatsWorker")]
    public void OpenTelemetry_TracerProvider_CanBeConfiguredForService(string serviceName, string customActivitySource)
    {
        var services = new ServiceCollection();

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: serviceName,
                    serviceVersion: "1.0.0")
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = "Testing"
                }))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource("MassTransit")
                    .AddSource(customActivitySource)
                    .SetSampler(new AlwaysOnSampler());
            });

        using var provider = services.BuildServiceProvider();
        var tracerProvider = provider.GetService<TracerProvider>();

        tracerProvider.Should().NotBeNull($"TracerProvider must be resolvable for {serviceName}");
    }
}
