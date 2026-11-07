using CatCafe.Server.Api.Common;
using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Application.Users.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterAsync(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.RegisterAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginAsync(
        [FromBody] LoginUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.LoginAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }
}
