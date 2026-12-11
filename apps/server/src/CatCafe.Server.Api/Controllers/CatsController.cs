using System.Security.Claims;
using CatCafe.Server.Api.Common;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Application.Cats.Services;
using CatCafe.Server.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Controllers;

[ApiController]
[Route("api/v1/cats")]
[Produces("application/json")]
public class CatsController : ControllerBase
{
    private readonly ICatService _catService;
    private readonly ICatEventsBroadcaster _broadcaster;

    public CatsController(ICatService catService, ICatEventsBroadcaster broadcaster)
    {
        _catService = catService;
        _broadcaster = broadcaster;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(claim, out userId);
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(CatDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCatAsync(
        [FromBody] CreateCatRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _catService.CreateCatAsync(userId, request, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        await _broadcaster.BroadcastCatCreatedAsync(result.Value, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [Authorize]
    [HttpGet("my")]
    [ProducesResponseType(typeof(IReadOnlyList<CatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyCatsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _catService.GetUserCatsAsync(userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CatDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCatByIdAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _catService.GetCatByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        return Ok(result.Value);
    }

    [Authorize]
    [HttpPost("{id:guid}/feed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> FeedCatAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _catService.FeedCatAsync(id, userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        await _broadcaster.BroadcastCatFedAsync(id, userId, cancellationToken);
        return Ok();
    }

    [Authorize]
    [HttpPost("{id:guid}/pet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> PetCatAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _catService.PetCatAsync(id, userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        await _broadcaster.BroadcastCatPettedAsync(id, userId, cancellationToken);
        return Ok();
    }
}
