using CatCafe.Server.Api.Common;
using CatCafe.Server.Api.Contracts.Users;
using CatCafe.Server.Application.Users.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        // For demonstration / MVP, assume userId extracted from User Claims or header
        var userId = Guid.Empty;
        var result = await _userService.GetCurrentUserAsync(userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }
}
