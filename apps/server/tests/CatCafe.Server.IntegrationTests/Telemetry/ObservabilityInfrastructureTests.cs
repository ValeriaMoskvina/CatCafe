using System.IO;
using System.Text.Json;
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

        // Alert rules
        content.Should().Contain("rule_files:");
        content.Should().Contain("alert.rules.yml");
    }

    [Fact]
    public void AlertRules_ShouldDefineAllRequiredPrometheusAlerts()
    {
        var repoRoot = FindRepoRoot();
        var alertRulesPath = Path.Combine(repoRoot, "deployments", "observability", "alert.rules.yml");
        File.Exists(alertRulesPath).Should().BeTrue("alert.rules.yml should exist");

        var content = File.ReadAllText(alertRulesPath);

        // Required alert rules from specification
        content.Should().Contain("alert: HighHttp5xxRate");
        content.Should().Contain("alert: HighHttpLatencyP95");
        content.Should().Contain("alert: RabbitMqQueueBacklog");
        content.Should().Contain("alert: DeadLetterQueueNotEmpty");
        content.Should().Contain("alert: OutboxProcessorLagging");
        content.Should().Contain("alert: SimulationTickOverrun");
    }

    [Fact]
    public void DockerCompose_ShouldConfigureObservabilityServices()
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

        // Grafana service
        content.Should().Contain("catcafe-grafana");
        content.Should().Contain("grafana/grafana");
        content.Should().Contain(":3000");

        // Prometheus alert rules mount
        content.Should().Contain("alert.rules.yml:/etc/prometheus/alert.rules.yml:ro");
    }

    [Fact]
    public void GrafanaProvisioningAndDashboards_ShouldBeValid()
    {
        var repoRoot = FindRepoRoot();
        var datasourcesPath = Path.Combine(repoRoot, "deployments", "grafana", "provisioning", "datasources", "datasources.yml");
        var dashboardsConfigPath = Path.Combine(repoRoot, "deployments", "grafana", "provisioning", "dashboards", "dashboards.yml");

        File.Exists(datasourcesPath).Should().BeTrue("datasources.yml should exist");
        File.Exists(dashboardsConfigPath).Should().BeTrue("dashboards.yml should exist");

        var datasourcesContent = File.ReadAllText(datasourcesPath);
        datasourcesContent.Should().Contain("name: Prometheus");
        datasourcesContent.Should().Contain("name: Jaeger");
        datasourcesContent.Should().Contain("name: Elasticsearch");

        var dashboardsDir = Path.Combine(repoRoot, "deployments", "grafana", "dashboards");
        Directory.Exists(dashboardsDir).Should().BeTrue("dashboards directory should exist");

        var dashboardFiles = new[] { "http-service.json", "rabbitmq-overview.json", "background-tasks.json" };
        foreach (var file in dashboardFiles)
        {
            var filePath = Path.Combine(dashboardsDir, file);
            File.Exists(filePath).Should().BeTrue($"{file} should exist");

            var jsonContent = File.ReadAllText(filePath);
            using var doc = JsonDocument.Parse(jsonContent);
            doc.RootElement.TryGetProperty("panels", out var panels).Should().BeTrue($"{file} should have panels property");
            panels.GetArrayLength().Should().BeGreaterThan(0, $"{file} should have at least one panel");
        }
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
