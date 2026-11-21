using CatCafe.Contracts.Observability;
using FluentAssertions;
using Xunit;

namespace CatCafe.Server.UnitTests.Observability;

public class CatCafeMetricsTests
{
    [Fact]
    public void CatCafeMetrics_AreProperlyConfigured()
    {
        CatCafeMetrics.HttpRequestDurationSeconds.Should().NotBeNull();
        CatCafeMetrics.HttpRequestsTotal.Should().NotBeNull();
        CatCafeMetrics.BackgroundTaskDurationSeconds.Should().NotBeNull();
        CatCafeMetrics.OutboxMessagesPending.Should().NotBeNull();
        CatCafeMetrics.TasksPending.Should().NotBeNull();
        CatCafeMetrics.TasksPendingTotal.Should().NotBeNull();
    }

    [Fact]
    public void OutboxAndTasksPending_GaugesAcceptValues()
    {
        CatCafeMetrics.OutboxMessagesPending.WithLabels("ready").Set(42);
        CatCafeMetrics.OutboxMessagesPending.WithLabels("dead_letter").Set(3);

        CatCafeMetrics.TasksPending.WithLabels("ready").Set(42);
        CatCafeMetrics.TasksPending.WithLabels("dead_letter").Set(3);

        CatCafeMetrics.TasksPendingTotal.WithLabels("ready").Set(42);
        CatCafeMetrics.TasksPendingTotal.WithLabels("dead_letter").Set(3);

        CatCafeMetrics.OutboxMessagesPending.WithLabels("ready").Value.Should().Be(42);
        CatCafeMetrics.OutboxMessagesPending.WithLabels("dead_letter").Value.Should().Be(3);

        CatCafeMetrics.TasksPending.WithLabels("ready").Value.Should().Be(42);
        CatCafeMetrics.TasksPending.WithLabels("dead_letter").Value.Should().Be(3);

        CatCafeMetrics.TasksPendingTotal.WithLabels("ready").Value.Should().Be(42);
        CatCafeMetrics.TasksPendingTotal.WithLabels("dead_letter").Value.Should().Be(3);
    }

    [Fact]
    public void BackgroundTaskDuration_ObservesLatency()
    {
        CatCafeMetrics.BackgroundTaskDurationSeconds
            .WithLabels("simulation_tick", "success")
            .Observe(0.012);

        CatCafeMetrics.BackgroundTaskDurationSeconds
            .WithLabels("vitals_tick", "success")
            .Observe(0.005);

        CatCafeMetrics.BackgroundTaskDurationSeconds
            .WithLabels("outbox_batch", "success")
            .Observe(0.045);
    }
}
