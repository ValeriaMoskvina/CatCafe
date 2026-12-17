using System.Diagnostics;
using System.Text.Json;
using CatCafe.Contracts.Observability;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using Serilog.Formatting;

namespace CatCafe.CatsWorker.Host.Logging;

public class CatCafeJsonFormatter : ITextFormatter
{
    private readonly string _serviceName;
    private readonly string _serviceVersion;
    private readonly string _environment;

    public CatCafeJsonFormatter(string serviceName, string serviceVersion, string environment)
    {
        _serviceName = serviceName;
        _serviceVersion = serviceVersion;
        _environment = environment;
    }

    public static void ApplyLoggingConfiguration(LoggerConfiguration loggerConfiguration, IConfiguration configuration)
    {
        var logLevelSection = configuration.GetSection("Logging:LogLevel");
        if (Enum.TryParse<Microsoft.Extensions.Logging.LogLevel>(logLevelSection["Default"], ignoreCase: true, out var defaultLevel))
        {
            loggerConfiguration.MinimumLevel.Is(MapLogLevel(defaultLevel));
        }

        foreach (var child in logLevelSection.GetChildren())
        {
            if (string.Equals(child.Key, "Default", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (Enum.TryParse<Microsoft.Extensions.Logging.LogLevel>(child.Value, ignoreCase: true, out var overrideLevel))
            {
                loggerConfiguration.MinimumLevel.Override(child.Key, MapLogLevel(overrideLevel));
            }
        }

        loggerConfiguration.ReadFrom.Configuration(configuration);
    }

    private static LogEventLevel MapLogLevel(Microsoft.Extensions.Logging.LogLevel level) => level switch
    {
        Microsoft.Extensions.Logging.LogLevel.Trace => LogEventLevel.Verbose,
        Microsoft.Extensions.Logging.LogLevel.Debug => LogEventLevel.Debug,
        Microsoft.Extensions.Logging.LogLevel.Information => LogEventLevel.Information,
        Microsoft.Extensions.Logging.LogLevel.Warning => LogEventLevel.Warning,
        Microsoft.Extensions.Logging.LogLevel.Error => LogEventLevel.Error,
        Microsoft.Extensions.Logging.LogLevel.Critical => LogEventLevel.Fatal,
        Microsoft.Extensions.Logging.LogLevel.None => LevelAlias.Off,
        _ => LogEventLevel.Information
    };

    public void Format(LogEvent logEvent, TextWriter output)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();

            writer.WriteString("@timestamp", logEvent.Timestamp.UtcDateTime.ToString("O"));

            writer.WriteString("log.level", logEvent.Level.ToString());
            writer.WriteString("level", logEvent.Level.ToString());

            writer.WriteString("service.name", _serviceName);
            writer.WriteString("service", _serviceName);
            writer.WriteString("service.version", _serviceVersion);
            writer.WriteString("service.environment", _environment);
            writer.WriteString("environment", _environment);

            string eventName = GetEventName(logEvent);
            writer.WriteString("event.name", eventName);
            writer.WriteString("event", eventName);

            writer.WriteString("message", logEvent.RenderMessage());

            var activity = Activity.Current;
            string? traceId = null;
            string? spanId = null;

            if (activity != null && activity.TraceId != default)
            {
                traceId = activity.TraceId.ToHexString();
                spanId = activity.SpanId.ToHexString();
            }
            else if (logEvent.Properties.TryGetValue("TraceId", out var tidProp) && tidProp is ScalarValue svTid && svTid.Value is string sTid)
            {
                traceId = sTid;
            }

            if (!string.IsNullOrEmpty(traceId))
            {
                writer.WriteString("trace.id", traceId);
                writer.WriteString("traceId", traceId);
            }
            else
            {
                writer.WriteNull("trace.id");
                writer.WriteNull("traceId");
            }

            if (!string.IsNullOrEmpty(spanId))
            {
                writer.WriteString("span.id", spanId);
                writer.WriteString("spanId", spanId);
            }
            else
            {
                writer.WriteNull("span.id");
                writer.WriteNull("spanId");
            }

            string? correlationId = GetCorrelationId(logEvent, activity);
            if (!string.IsNullOrEmpty(correlationId))
            {
                writer.WriteString("correlation.id", correlationId);
                writer.WriteString("correlationId", correlationId);
            }
            else
            {
                writer.WriteNull("correlation.id");
                writer.WriteNull("correlationId");
            }

            if (logEvent.Exception != null)
            {
                writer.WriteString("error.type", logEvent.Exception.GetType().FullName);
                writer.WriteString("error.message", logEvent.Exception.Message);
                writer.WriteString("error.stack_trace", logEvent.Exception.ToString());
            }

            writer.WriteStartObject("metadata");
            foreach (var property in logEvent.Properties)
            {
                if (IsInternalProperty(property.Key))
                {
                    continue;
                }

                writer.WritePropertyName(NormalizePropertyName(property.Key));
                WritePropertyValue(writer, property.Value, property.Key);
            }
            writer.WriteEndObject();

            writer.WriteEndObject();
        }

        output.WriteLine(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    private static string GetEventName(LogEvent logEvent)
    {
        if (logEvent.Properties.TryGetValue("EventName", out var ev) && ev is ScalarValue svEv && svEv.Value != null)
        {
            return svEv.Value.ToString()!;
        }
        if (logEvent.Properties.TryGetValue("event.name", out var evDot) && evDot is ScalarValue svEvDot && svEvDot.Value != null)
        {
            return svEvDot.Value.ToString()!;
        }
        if (logEvent.Properties.TryGetValue("EventId", out var eid) && eid is StructureValue stEid)
        {
            var nameProp = stEid.Properties.FirstOrDefault(p => p.Name == "Name");
            if (nameProp?.Value is ScalarValue svName && svName.Value != null)
            {
                return svName.Value.ToString()!;
            }
        }
        if (logEvent.Properties.TryGetValue("ActionName", out var an) && an is ScalarValue svAn && svAn.Value != null)
        {
            return svAn.Value.ToString()!;
        }
        if (logEvent.Properties.TryGetValue("SourceContext", out var sc) && sc is ScalarValue svSc && svSc.Value != null)
        {
            var source = svSc.Value.ToString()!;
            var lastDot = source.LastIndexOf('.');
            return lastDot >= 0 ? source[(lastDot + 1)..] : source;
        }

        return "ApplicationEvent";
    }

    private static string? GetCorrelationId(LogEvent logEvent, Activity? activity)
    {
        if (logEvent.Properties.TryGetValue("CorrelationId", out var c1) && c1 is ScalarValue sv1 && sv1.Value != null)
        {
            return sv1.Value.ToString();
        }
        if (logEvent.Properties.TryGetValue("correlation_id", out var c2) && c2 is ScalarValue sv2 && sv2.Value != null)
        {
            return sv2.Value.ToString();
        }
        if (logEvent.Properties.TryGetValue("correlationId", out var c3) && c3 is ScalarValue sv3 && sv3.Value != null)
        {
            return sv3.Value.ToString();
        }
        if (logEvent.Properties.TryGetValue("X-Correlation-ID", out var c4) && c4 is ScalarValue sv4 && sv4.Value != null)
        {
            return sv4.Value.ToString();
        }

        if (activity != null)
        {
            var baggage = activity.GetBaggageItem("correlation_id")
                       ?? activity.GetBaggageItem("correlationId")
                       ?? activity.GetBaggageItem("CorrelationId");
            if (!string.IsNullOrEmpty(baggage))
            {
                return baggage;
            }
        }

        return CorrelationContext.Current;
    }

    private static bool IsInternalProperty(string key)
    {
        return key is "EventId" or "EventName" or "event.name" or "CorrelationId"
            or "correlation_id" or "correlationId" or "TraceId" or "SpanId"
            or "service.name" or "service.version" or "service.environment"
            or "ActionId" or "RequestId";
    }

    private static string NormalizePropertyName(string key)
    {
        return key.Replace('@', '_');
    }

    private static bool IsSensitive(string propertyName)
    {
        return propertyName.Contains("password", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("secret", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("token", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("pwd", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("authorization", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("cookie", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("email", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("apikey", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("api_key", StringComparison.OrdinalIgnoreCase)
            || propertyName.Contains("connectionstring", StringComparison.OrdinalIgnoreCase);
    }

    private static void WritePropertyValue(Utf8JsonWriter writer, LogEventPropertyValue propertyValue, string propertyName)
    {
        if (IsSensitive(propertyName))
        {
            if (propertyValue is ScalarValue sv && sv.Value is string str && str.Length > 16 && (propertyName.Contains("token", StringComparison.OrdinalIgnoreCase) || propertyName.Contains("authorization", StringComparison.OrdinalIgnoreCase)))
            {
                writer.WriteStringValue(str[..4] + "...[MASKED]..." + str[^4..]);
            }
            else
            {
                writer.WriteStringValue("[PROTECTED]");
            }
            return;
        }

        switch (propertyValue)
        {
            case ScalarValue scalar:
                WriteScalar(writer, scalar.Value, propertyName);
                break;
            case SequenceValue seq:
                writer.WriteStartArray();
                foreach (var elem in seq.Elements)
                {
                    WritePropertyValue(writer, elem, propertyName);
                }
                writer.WriteEndArray();
                break;
            case StructureValue struc:
                writer.WriteStartObject();
                foreach (var prop in struc.Properties)
                {
                    writer.WritePropertyName(NormalizePropertyName(prop.Name));
                    WritePropertyValue(writer, prop.Value, prop.Name);
                }
                writer.WriteEndObject();
                break;
            case DictionaryValue dict:
                writer.WriteStartObject();
                foreach (var kvp in dict.Elements)
                {
                    var keyStr = kvp.Key.Value?.ToString() ?? "";
                    writer.WritePropertyName(NormalizePropertyName(keyStr));
                    WritePropertyValue(writer, kvp.Value, keyStr);
                }
                writer.WriteEndObject();
                break;
            default:
                writer.WriteStringValue(propertyValue.ToString());
                break;
        }
    }

    private static void WriteScalar(Utf8JsonWriter writer, object? value, string propertyName)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }

        if (IsSensitive(propertyName))
        {
            if (value is string str && str.Length > 16 && (propertyName.Contains("token", StringComparison.OrdinalIgnoreCase) || propertyName.Contains("authorization", StringComparison.OrdinalIgnoreCase)))
            {
                writer.WriteStringValue(str[..4] + "...[MASKED]..." + str[^4..]);
            }
            else
            {
                writer.WriteStringValue("[PROTECTED]");
            }
            return;
        }

        switch (value)
        {
            case string s:
                writer.WriteStringValue(s);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
            case byte by:
                writer.WriteNumberValue(by);
                break;
            case short sh:
                writer.WriteNumberValue(sh);
                break;
            case int i:
                writer.WriteNumberValue(i);
                break;
            case long l:
                writer.WriteNumberValue(l);
                break;
            case float f:
                writer.WriteNumberValue(f);
                break;
            case double d:
                writer.WriteNumberValue(d);
                break;
            case decimal dec:
                writer.WriteNumberValue(dec);
                break;
            case DateTime dt:
                writer.WriteStringValue(dt.ToUniversalTime().ToString("O"));
                break;
            case DateTimeOffset dto:
                writer.WriteStringValue(dto.ToUniversalTime().ToString("O"));
                break;
            case Guid g:
                writer.WriteStringValue(g.ToString());
                break;
            default:
                writer.WriteStringValue(value.ToString());
                break;
        }
    }
}
