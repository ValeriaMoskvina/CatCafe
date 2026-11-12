using System.IO;
using FluentAssertions;
using Xunit;

namespace CatCafe.E2E.Tests;

public sealed class ObservabilityInfrastructureTests
{
    private static string GetRepositoryRoot()
    {
        var currentDir = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(currentDir))
        {
            if (File.Exists(Path.Combine(currentDir, "CatCafe.sln")))
            {
                return currentDir;
            }
            currentDir = Directory.GetParent(currentDir)?.FullName;
        }
        return Directory.GetCurrentDirectory();
    }

    [Fact]
    public void RabbitMqConfiguration_ShouldEnablePrometheusPluginAndPort()
    {
        var repoRoot = GetRepositoryRoot();
        var confPath = Path.Combine(repoRoot, "deployments", "rabbitmq", "rabbitmq.conf");
        var pluginsPath = Path.Combine(repoRoot, "deployments", "rabbitmq", "enabled_plugins");

        File.Exists(confPath).Should().BeTrue("rabbitmq.conf must exist");
        var confContent = File.ReadAllText(confPath);
        confContent.Should().Contain("prometheus.tcp.port = 15692");

        File.Exists(pluginsPath).Should().BeTrue("enabled_plugins must exist");
        var pluginsContent = File.ReadAllText(pluginsPath);
        pluginsContent.Should().Contain("rabbitmq_prometheus");
    }

    [Fact]
    public void PrometheusConfiguration_ShouldContainExpectedScrapeJobs()
    {
        var repoRoot = GetRepositoryRoot();
        var promConfigPath = Path.Combine(repoRoot, "deployments", "observability", "prometheus.yml");

        File.Exists(promConfigPath).Should().BeTrue("prometheus.yml must exist");
        var content = File.ReadAllText(promConfigPath);

        content.Should().Contain("job_name: 'prometheus'");
        content.Should().Contain("job_name: 'rabbitmq'");
        content.Should().Contain("rabbitmq:15692");
        content.Should().Contain("job_name: 'otel-collector'");
        content.Should().Contain("otel-collector:8889");
        content.Should().Contain("job_name: 'catcafe-server'");
        content.Should().Contain("job_name: 'cats-brain'");
        content.Should().Contain("job_name: 'cats-worker'");
    }

    [Fact]
    public void OtelCollectorConfiguration_ShouldContainOtlpAndJaegerExporters()
    {
        var repoRoot = GetRepositoryRoot();
        var otelConfigPath = Path.Combine(repoRoot, "deployments", "observability", "otel-collector-config.yml");

        File.Exists(otelConfigPath).Should().BeTrue("otel-collector-config.yml must exist");
        var content = File.ReadAllText(otelConfigPath);

        content.Should().Contain("endpoint: 0.0.0.0:4317");
        content.Should().Contain("endpoint: 0.0.0.0:4318");
        content.Should().Contain("otlp/jaeger");
        content.Should().Contain("endpoint: jaeger:4317");
        content.Should().Contain("endpoint: 0.0.0.0:8889");
    }

    [Fact]
    public void DockerCompose_ShouldDefineAllObservabilityServicesAndPorts()
    {
        var repoRoot = GetRepositoryRoot();
        var composePath = Path.Combine(repoRoot, "deployments", "docker-compose.yml");

        File.Exists(composePath).Should().BeTrue("docker-compose.yml must exist");
        var content = File.ReadAllText(composePath);

        content.Should().Contain("jaeger:");
        content.Should().Contain("16686");
        content.Should().Contain("prometheus:");
        content.Should().Contain("9090");
        content.Should().Contain("otel-collector:");
        content.Should().Contain("4317:4317");
        content.Should().Contain("4318:4318");
        content.Should().Contain("elasticsearch:");
        content.Should().Contain("9200");
        content.Should().Contain("kibana:");
        content.Should().Contain("5601");
        content.Should().Contain("15692:15692");

        content.Should().Contain("prometheus-data:");
        content.Should().Contain("elasticsearch-data:");
    }
}
