using CatCafe.Server.Api.Filters;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Application.Users.Validators;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CatCafe.Server.UnitTests.Api;

public class ValidationActionFilterTests
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ValidationActionFilter _filter;

    public ValidationActionFilterTests()
    {
        var services = new ServiceCollection();
        services.AddValidatorsFromAssemblyContaining<RegisterUserRequestValidator>();
        _serviceProvider = services.BuildServiceProvider();
        _filter = new ValidationActionFilter(_serviceProvider);
    }

    private static ActionExecutingContext CreateContext(object argument, string argumentName = "request")
    {
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ActionDescriptor());

        var context = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?> { [argumentName] = argument },
            new object());

        return context;
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenArgumentIsValid_CallsNextDelegate()
    {
        var validRequest = new RegisterUserRequest("validUser", "valid@test.com", "secure123");
        var context = CreateContext(validRequest);
        var nextCalled = false;

        ActionExecutionDelegate next = () =>
        {
            nextCalled = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        };

        await _filter.OnActionExecutionAsync(context, next);

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task OnActionExecutionAsync_WhenArgumentIsInvalid_ThrowsValidationException()
    {
        var invalidRequest = new RegisterUserRequest("", "invalid-email", "123");
        var context = CreateContext(invalidRequest);
        var nextCalled = false;

        ActionExecutionDelegate next = () =>
        {
            nextCalled = true;
            return Task.FromResult<ActionExecutedContext>(null!);
        };

        var act = async () => await _filter.OnActionExecutionAsync(context, next);

        await act.Should().ThrowAsync<ValidationException>();
        nextCalled.Should().BeFalse();
    }
}
