using System.Diagnostics;
using CatCafe.Server.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace CatCafe.Server.UnitTests.Api;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenIncomingHeaderPresent_UsesIncomingCorrelationId()
    {
        var context = new DefaultHttpContext();
        var incomingCorrelationId = "incoming-cid-12345";
        context.Request.Headers[CorrelationIdMiddleware.CorrelationIdHeaderName] = incomingCorrelationId;

        string? capturedItem = null;
        RequestDelegate next = ctx =>
        {
            capturedItem = ctx.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();
            return Task.CompletedTask;
        };

        var middleware = new CorrelationIdMiddleware(next);
        await middleware.InvokeAsync(context);

        capturedItem.Should().Be(incomingCorrelationId);
        context.Items[CorrelationIdMiddleware.CorrelationIdItemKey].Should().Be(incomingCorrelationId);
    }

    [Fact]
    public async Task InvokeAsync_WhenIncomingHeaderMissing_GeneratesValidGuid()
    {
        var context = new DefaultHttpContext();

        string? capturedItem = null;
        RequestDelegate next = ctx =>
        {
            capturedItem = ctx.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();
            return Task.CompletedTask;
        };

        var middleware = new CorrelationIdMiddleware(next);
        await middleware.InvokeAsync(context);

        capturedItem.Should().NotBeNullOrWhiteSpace();
        Guid.TryParse(capturedItem, out var parsedGuid).Should().BeTrue();
        parsedGuid.Should().NotBeEmpty();
    }

    [Fact]
    public async Task InvokeAsync_WhenActivityActive_SetsBaggageAndTag()
    {
        var activitySource = new ActivitySource("Test.Correlation.Source");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestRequestSpan");
        activity.Should().NotBeNull();

        var context = new DefaultHttpContext();
        var correlationId = "baggage-test-cid";
        context.Request.Headers[CorrelationIdMiddleware.CorrelationIdHeaderName] = correlationId;

        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(context);

        activity!.GetBaggageItem("correlation_id").Should().Be(correlationId);
        activity.Tags.Should().Contain(t => t.Key == "correlation_id" && t.Value == correlationId);
    }
}
