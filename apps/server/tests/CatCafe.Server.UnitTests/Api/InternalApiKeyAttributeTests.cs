using CatCafe.Contracts;
using CatCafe.Server.Api.Filters;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.UnitTests.Api;

public class InternalApiKeyAttributeTests
{
    private static async Task<(ActionExecutingContext Context, bool NextCalled)> RunAsync(string? configuredKey, string? headerValue)
    {
        var settings = new Dictionary<string, string?>();
        if (configuredKey != null)
        {
            settings[InternalApiDefaults.SyncKeyConfigurationKey] = configuredKey;
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddLogging()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        if (headerValue != null)
        {
            httpContext.Request.Headers[InternalApiDefaults.HeaderName] = headerValue;
        }

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(actionContext, new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());

        var nextCalled = false;
        await new InternalApiKeyAttribute().OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        });

        return (context, nextCalled);
    }

    [Fact]
    public async Task MissingHeader_Returns401_AndDoesNotRunAction()
    {
        var (context, nextCalled) = await RunAsync("secret-key", null);

        nextCalled.Should().BeFalse();
        context.Result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task WrongKey_Returns401_AndDoesNotRunAction()
    {
        var (context, nextCalled) = await RunAsync("secret-key", "other-key");

        nextCalled.Should().BeFalse();
        context.Result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task CorrectKey_RunsAction()
    {
        var (context, nextCalled) = await RunAsync("secret-key", "secret-key");

        nextCalled.Should().BeTrue();
        context.Result.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task KeyNotConfigured_DeniesEvenWithMatchingEmptyHeader(string? configured)
    {
        var (context, nextCalled) = await RunAsync(configured, configured ?? string.Empty);

        nextCalled.Should().BeFalse();
        context.Result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
    }
}
