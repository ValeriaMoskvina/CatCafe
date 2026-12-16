using System.Diagnostics;
using System.Text.Json;
using CatCafe.Server.Api.Logging;
using FluentAssertions;
using Serilog.Events;
using Serilog.Parsing;
using Xunit;

namespace CatCafe.Server.UnitTests.Logging;

public class CatCafeJsonFormatterTests
{
    private readonly CatCafeJsonFormatter _formatter = new("test-service", "1.0.0", "Testing");

    [Fact]
    public void Format_OutputsValidJson_WithRequiredStandardFields()
    {
        var timestamp = new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);
        var messageTemplate = new MessageTemplateParser().Parse("User {UserId} performed {Action}");
        var properties = new List<LogEventProperty>
        {
            new("UserId", new ScalarValue(42)),
            new("Action", new ScalarValue("Login")),
            new("EventName", new ScalarValue("UserLoggedIn"))
        };
        var logEvent = new LogEvent(timestamp, LogEventLevel.Information, null, messageTemplate, properties);

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        root.GetProperty("@timestamp").GetString().Should().Be("2026-11-23T12:00:00.0000000Z");
        root.GetProperty("log.level").GetString().Should().Be("Information");
        root.GetProperty("service.name").GetString().Should().Be("test-service");
        root.GetProperty("service.version").GetString().Should().Be("1.0.0");
        root.GetProperty("service.environment").GetString().Should().Be("Testing");
        root.GetProperty("event.name").GetString().Should().Be("UserLoggedIn");
        root.GetProperty("message").GetString().Should().Be("User 42 performed \"Login\"");

        var metadata = root.GetProperty("metadata");
        metadata.GetProperty("UserId").GetInt32().Should().Be(42);
        metadata.GetProperty("Action").GetString().Should().Be("Login");
    }

    [Fact]
    public void Format_WhenActivityActive_IncludesTraceAndSpanId()
    {
        var activitySource = new ActivitySource("Test.Logging.Source");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestLoggingSpan");
        activity.Should().NotBeNull();

        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Information,
            null,
            new MessageTemplateParser().Parse("Active trace log"),
            Enumerable.Empty<LogEventProperty>());

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        root.GetProperty("trace.id").GetString().Should().Be(activity!.TraceId.ToHexString());
        root.GetProperty("traceId").GetString().Should().Be(activity.TraceId.ToHexString());
        root.GetProperty("span.id").GetString().Should().Be(activity.SpanId.ToHexString());
        root.GetProperty("spanId").GetString().Should().Be(activity.SpanId.ToHexString());
    }

    [Fact]
    public void Format_WhenNoActivityActive_OutputsNullTraceAndSpanId()
    {
        Activity.Current = null;

        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Information,
            null,
            new MessageTemplateParser().Parse("No trace log"),
            Enumerable.Empty<LogEventProperty>());

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        root.GetProperty("trace.id").ValueKind.Should().Be(JsonValueKind.Null);
        root.GetProperty("span.id").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public void Format_WithCorrelationId_ExtractsFromPropertiesOrBaggage()
    {
        var correlationId = Guid.NewGuid().ToString();
        var properties = new List<LogEventProperty>
        {
            new("CorrelationId", new ScalarValue(correlationId))
        };
        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Information,
            null,
            new MessageTemplateParser().Parse("Log with correlation"),
            properties);

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        root.GetProperty("correlation.id").GetString().Should().Be(correlationId);
        root.GetProperty("correlationId").GetString().Should().Be(correlationId);
    }

    [Fact]
    public void Format_WithException_OutputsErrorFields()
    {
        Exception ex;
        try
        {
            throw new InvalidOperationException("Simulation engine stall");
        }
        catch (Exception caught)
        {
            ex = caught;
        }

        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Error,
            ex,
            new MessageTemplateParser().Parse("Operation failed"),
            Enumerable.Empty<LogEventProperty>());

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        root.GetProperty("error.type").GetString().Should().Be("System.InvalidOperationException");
        root.GetProperty("error.message").GetString().Should().Be("Simulation engine stall");
        root.GetProperty("error.stack_trace").GetString().Should().Contain("CatCafeJsonFormatterTests");
    }

    [Fact]
    public void Format_WithSensitiveFields_MasksValues()
    {
        var properties = new List<LogEventProperty>
        {
            new("Password", new ScalarValue("SuperSecretPassword123!")),
            new("JwtToken", new ScalarValue("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.dozjgNryP4J3jVmNHl0w5N_XgL0n3I9PlFUP0THs_w8")),
            new("SecretKey", new ScalarValue("top-secret-key-456")),
            new("UserEmail", new ScalarValue("alice@example.com")),
            new("InternalApiKey", new ScalarValue("internal-key-999")),
            new("ConnectionString", new ScalarValue("Host=postgres;Password=secret"))
        };

        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow,
            LogEventLevel.Information,
            null,
            new MessageTemplateParser().Parse("User authentication attempt"),
            properties);

        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);

        var jsonString = writer.ToString().Trim();
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;
        var metadata = root.GetProperty("metadata");

        metadata.GetProperty("Password").GetString().Should().Be("[PROTECTED]");
        metadata.GetProperty("SecretKey").GetString().Should().Be("[PROTECTED]");
        metadata.GetProperty("UserEmail").GetString().Should().Be("[PROTECTED]");
        metadata.GetProperty("InternalApiKey").GetString().Should().Be("[PROTECTED]");
        metadata.GetProperty("ConnectionString").GetString().Should().Be("[PROTECTED]");
        var maskedToken = metadata.GetProperty("JwtToken").GetString();
        maskedToken.Should().StartWith("eyJh");
        maskedToken.Should().EndWith("_w8");
        maskedToken.Should().Contain("[MASKED]");
        maskedToken.Should().NotContain("eyJzdWIi");
    }
}
