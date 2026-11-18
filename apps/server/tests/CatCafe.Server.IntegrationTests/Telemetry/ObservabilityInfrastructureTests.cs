using System.IO;
using FluentAssertions;
using Xunit;

namespace CatCafe.Server.IntegrationTests.Telemetry;

public class ObservabilityInfrastructureTests
{
    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "CatCafe.sln")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find repository root containing CatCafe.sln");
    }

    [Fact]
    public void PrometheusConfig_ShouldContainAllExportersAndServices()
    {
        var repoRoot = FindRepoRoot();
        var prometheusConfigPath = Path.Combine(repoRoot, "deployments", "observability", "prometheus.yml");
        File.Exists(prometheusConfigPath).Should().BeTrue("prometheus.yml should exist");

        var content = File.ReadAllText(prometheusConfigPath);

        // RabbitMQ exporter
        content.Should().Contain("job_name: 'rabbitmq'");
        content.Should().Contain("rabbitmq:15692");

        // Postgres exporter
        content.Should().Contain("job_name: 'postgres'");
        content.Should().Contain("postgres-exporter:9187");

        // Application services
        content.Should().Contain("job_name: 'catcafe-server'");
        content.Should().Contain("server:8080");
        content.Should().Contain("job_name: 'cats-brain'");
        content.Should().Contain("cats-brain:8080");
        content.Should().Contain("job_name: 'cats-worker'");
        content.Should().Contain("cats-worker:8080");
    }

    [Fact]
    public void DockerCompose_ShouldConfigurePostgresExporterAndRabbitMqPrometheus()
    {
        var repoRoot = FindRepoRoot();
        var dockerComposePath = Path.Combine(repoRoot, "deployments", "docker-compose.yml");
        File.Exists(dockerComposePath).Should().BeTrue("docker-compose.yml should exist");

        var content = File.ReadAllText(dockerComposePath);

        // Postgres exporter service
        content.Should().Contain("catcafe-postgres-exporter");
        content.Should().Contain("postgres-exporter");
        content.Should().Contain(":9187");
        content.Should().Contain("DATA_SOURCE_NAME");

        // RabbitMQ Prometheus port
        content.Should().Contain("15692:15692");
    }

    [Fact]
    public void RabbitMqConfig_ShouldEnablePrometheusPlugin()
    {
        var repoRoot = FindRepoRoot();
        var rabbitConfPath = Path.Combine(repoRoot, "deployments", "rabbitmq", "rabbitmq.conf");
        var enabledPluginsPath = Path.Combine(repoRoot, "deployments", "rabbitmq", "enabled_plugins");

        File.Exists(rabbitConfPath).Should().BeTrue("rabbitmq.conf should exist");
        File.Exists(enabledPluginsPath).Should().BeTrue("enabled_plugins should exist");

        var rabbitConf = File.ReadAllText(rabbitConfPath);
        rabbitConf.Should().Contain("prometheus.tcp.port = 15692");

        var plugins = File.ReadAllText(enabledPluginsPath);
        plugins.Should().Contain("rabbitmq_prometheus");
    }
}
