using CatCafe.CatsBrain.Application;
using CatCafe.CatsBrain.Application.Configuration;
using CatCafe.CatsBrain.Host;
using CatCafe.CatsBrain.Host.Configuration;
using CatCafe.CatsBrain.Host.HealthChecks;
using CatCafe.CatsBrain.Host.Logging;
using CatCafe.CatsBrain.Infrastructure;
using CatCafe.CatsBrain.Infrastructure.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    var env = context.HostingEnvironment.EnvironmentName;
    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0";

    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
        .MinimumLevel.Override("System", LogEventLevel.Warning);

    CatCafeJsonFormatter.ApplyLoggingConfiguration(configuration, context.Configuration);

    configuration
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(new CatCafeJsonFormatter("catcafe-cats-brain", version, env));
});

var otlpEndpoint = builder.Configuration["Otel:Endpoint"]
    ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
    ?? "http://localhost:4317";

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(
            serviceName: "catcafe-cats-brain",
            serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = builder.Environment.EnvironmentName
        }))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation(options =>
            {
                options.Filter = httpContext =>
                    !httpContext.Request.Path.StartsWithSegments("/health") &&
                    !httpContext.Request.Path.StartsWithSegments("/metrics");
                options.RecordException = true;
            })
            .AddHttpClientInstrumentation()
            .AddSource("MassTransit")
            .AddSource("CatCafe.CatsBrain");

        if (builder.Environment.IsDevelopment())
        {
            tracing.SetSampler(new AlwaysOnSampler());
        }
        else
        {
            tracing.SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.2)));
        }

        tracing.AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri(otlpEndpoint);
            options.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
        });
    });

builder.Services.Configure<SimulationOptions>(builder.Configuration.GetSection(SimulationOptions.SectionName));
builder.Services.Configure<FeatureFlagsOptions>(builder.Configuration.GetSection(FeatureFlagsOptions.SectionName));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<SimulationHostedService>();
builder.Services.AddHttpClient();

var healthChecksBuilder = builder.Services.AddHealthChecks();
var rabbitMqOptions = builder.Configuration
    .GetSection(RabbitMqOptions.SectionName)
    .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services.AddSingleton(_ => new RabbitMqHealthCheckConnectionProvider(
    rabbitMqOptions.Host,
    rabbitMqOptions.Port,
    rabbitMqOptions.VirtualHost,
    rabbitMqOptions.Username,
    rabbitMqOptions.Password));

healthChecksBuilder.AddRabbitMQ(
    sp => sp.GetRequiredService<RabbitMqHealthCheckConnectionProvider>().GetConnectionAsync(),
    name: "rabbitmq",
    tags: new[] { "ready" },
    timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapMetrics("/metrics");

await app.RunAsync();

public partial class Program { }
