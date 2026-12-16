using CatCafe.Contracts.Observability;
using CatCafe.Server.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Xunit;

namespace CatCafe.Server.UnitTests.Observability;

public class HttpMetricsMiddlewareTests
{
    [Fact]
    public void GetNormalizedRoute_WhenRouteEndpointPresent_ReturnsNormalizedTemplate()
    {
        var context = new DefaultHttpContext();
        var routePattern = RoutePatternFactory.Parse("api/v1/cats/{id:guid}");
        var endpoint = new RouteEndpoint(
            _ => Task.CompletedTask,
            routePattern,
            0,
            EndpointMetadataCollection.Empty,
            "GetCatById");

        context.SetEndpoint(endpoint);

        var normalized = HttpMetricsMiddleware.GetNormalizedRoute(context);
        normalized.Should().Be("/api/v1/cats/{id:guid}");
    }

    [Fact]
    public void GetNormalizedRoute_WhenHealthCheck_ReturnsHealth()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/health/ready";

        var normalized = HttpMetricsMiddleware.GetNormalizedRoute(context);
        normalized.Should().Be("/health");
    }

    [Fact]
    public void GetNormalizedRoute_WhenHubEndpoint_ReturnsHubRoute()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/hubs/cafe";

        var normalized = HttpMetricsMiddleware.GetNormalizedRoute(context);
        normalized.Should().Be("/hubs/cafe");
    }

    [Fact]
    public void GetNormalizedRoute_WhenNoEndpointMatch_ReturnsUnmatched()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/unknown/random/path";

        var normalized = HttpMetricsMiddleware.GetNormalizedRoute(context);
        normalized.Should().Be("unmatched");
    }

    [Theory]
    [InlineData(200, "2xx")]
    [InlineData(201, "2xx")]
    [InlineData(301, "3xx")]
    [InlineData(400, "4xx")]
    [InlineData(404, "4xx")]
    [InlineData(500, "5xx")]
    [InlineData(503, "5xx")]
    public void GetStatusFamily_MapsStatusCodesCorrectly(int statusCode, string expectedFamily)
    {
        var context = new DefaultHttpContext();
        var family = HttpMetricsMiddleware.GetStatusFamily(context, statusCode);
        family.Should().Be(expectedFamily);
    }

    [Fact]
    public void GetStatusFamily_WhenCanceled_ReturnsCanceled()
    {
        var context = new DefaultHttpContext();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        context.RequestAborted = cts.Token;

        var family = HttpMetricsMiddleware.GetStatusFamily(context, 200);
        family.Should().Be("canceled");
    }

    [Fact]
    public async Task InvokeAsync_RecordsMetricsForRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/v1/cats";
        context.Response.StatusCode = 200;

        var routePattern = RoutePatternFactory.Parse("api/v1/cats");
        context.SetEndpoint(new RouteEndpoint(
            _ => Task.CompletedTask,
            routePattern,
            0,
            EndpointMetadataCollection.Empty,
            "GetCats"));

        var middleware = new HttpMetricsMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(context);

        var counterValue = CatCafeMetrics.HttpRequestsTotal
            .WithLabels("GET", "/api/v1/cats", "200", "2xx")
            .Value;

        counterValue.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task InvokeAsync_WhenExceptionHandlerClearsEndpoint_PreservesRouteFromExceptionFeature()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/auth/register";

        var routePattern = RoutePatternFactory.Parse("api/v1/auth/register");
        var endpoint = new RouteEndpoint(
            _ => Task.CompletedTask,
            routePattern,
            0,
            EndpointMetadataCollection.Empty,
            "Register");

        var beforeCount = CatCafeMetrics.HttpRequestsTotal
            .WithLabels("POST", "/api/v1/auth/register", "400", "4xx")
            .Value;

        var middleware = new HttpMetricsMiddleware(ctx =>
        {
            ctx.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature
            {
                Error = new InvalidOperationException("Validation failed"),
                Path = "/api/v1/auth/register",
                Endpoint = endpoint
            });
            ctx.SetEndpoint(null);
            ctx.Response.StatusCode = 400;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        var afterCount = CatCafeMetrics.HttpRequestsTotal
            .WithLabels("POST", "/api/v1/auth/register", "400", "4xx")
            .Value;

        afterCount.Should().Be(beforeCount + 1);
    }
}
