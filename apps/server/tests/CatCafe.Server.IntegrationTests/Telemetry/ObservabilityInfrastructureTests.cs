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

        content.Should().Contain("job_name: 'rabbitmq'");
        content.Should().Contain("rabbitmq:15692");

        content.Should().Contain("job_name: 'postgres'");
        content.Should().Contain("postgres-exporter:9187");

        content.Should().Contain("job_name: 'catcafe-server'");
        content.Should().Contain("server:80");
        content.Should().Contain("job_name: 'cats-brain'");
        content.Should().Contain("cats-brain:80");
        content.Should().Contain("job_name: 'cats-worker'");
        content.Should().Contain("cats-worker:80");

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

        content.Should().Contain("catcafe-postgres-exporter");
        content.Should().Contain("postgres-exporter");
        content.Should().Contain(":9187");
        content.Should().Contain("DATA_SOURCE_NAME");

        content.Should().Contain("15692:15692");

        content.Should().Contain("catcafe-grafana");
        content.Should().Contain("grafana/grafana");
        content.Should().Contain(":3000");

        content.Should().Contain("alert.rules.yml:/etc/prometheus/alert.rules.yml:ro");

        // Fluent Bit log shipper service & fluentd driver
        content.Should().Contain("catcafe-fluent-bit");
        content.Should().Contain("fluent-bit.conf:/fluent-bit/etc/fluent-bit.conf:ro");
        content.Should().Contain("driver: fluentd");
        content.Should().Contain("tag: \"catcafe.server\"");
        content.Should().Contain("tag: \"catcafe.cats-brain\"");
        content.Should().Contain("tag: \"catcafe.cats-worker\"");
    }

    [Fact]
    public void FluentBitConfig_ShouldParseJsonAndShipToElasticsearch()
    {
        var repoRoot = FindRepoRoot();
        var fluentBitPath = Path.Combine(repoRoot, "deployments", "observability", "fluent-bit.conf");
        var parsersPath = Path.Combine(repoRoot, "deployments", "observability", "parsers.conf");

        File.Exists(fluentBitPath).Should().BeTrue("fluent-bit.conf should exist");
        File.Exists(parsersPath).Should().BeTrue("parsers.conf should exist");

        var fluentBitContent = File.ReadAllText(fluentBitPath);
        fluentBitContent.Should().Contain("Port            24224");
        fluentBitContent.Should().Contain("Parser          catcafe_json");
        fluentBitContent.Should().Contain("Host            elasticsearch");
        fluentBitContent.Should().Contain("Logstash_Prefix catcafe-logs");
        fluentBitContent.Should().Contain("Suppress_Type_Name On");
        fluentBitContent.Should().Contain("Replace_Dots    On");

        var parsersContent = File.ReadAllText(parsersPath);
        parsersContent.Should().Contain("Name        catcafe_json");
        parsersContent.Should().Contain("Format      json");
        parsersContent.Should().Contain("Time_Key    @timestamp");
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
