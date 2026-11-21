using Prometheus;

namespace CatCafe.Contracts.Observability;

public static class CatCafeMetrics
{
    public static readonly Histogram HttpRequestDurationSeconds = Metrics.CreateHistogram(
        "http_request_duration_seconds",
        "HTTP request duration in seconds.",
        new HistogramConfiguration
        {
            LabelNames = new[] { "method", "route", "status_code" },
            Buckets = new[] { 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1.0, 2.5, 5.0, 10.0 }
        });

    public static readonly Counter HttpRequestsTotal = Metrics.CreateCounter(
        "http_requests_total",
        "Total number of HTTP requests processed.",
        new CounterConfiguration
        {
            LabelNames = new[] { "method", "route", "status_code", "status_family" }
        });

    public static readonly Histogram BackgroundTaskDurationSeconds = Metrics.CreateHistogram(
        "background_task_duration_seconds",
        "Duration of background tasks in seconds.",
        new HistogramConfiguration
        {
            LabelNames = new[] { "task_name", "status" },
            Buckets = new[] { 0.001, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1.0, 2.0, 5.0 }
        });

    public static readonly Gauge OutboxMessagesPending = Metrics.CreateGauge(
        "outbox_messages_pending",
        "Current number of pending outbox messages in the database.",
        new GaugeConfiguration
        {
            LabelNames = new[] { "status" }
        });

    public static readonly Gauge TasksPending = Metrics.CreateGauge(
        "tasks_pending",
        "Current number of pending background tasks or queue items.",
        new GaugeConfiguration
        {
            LabelNames = new[] { "status" }
        });

    public static readonly Gauge TasksPendingTotal = Metrics.CreateGauge(
        "tasks_pending_total",
        "Deprecated: Current number of pending tasks or queue items. Alias for tasks_pending for legacy dashboards.",
        new GaugeConfiguration
        {
            LabelNames = new[] { "status" }
        });
}
