using CatCafe.Server.Api.Common;
using CatCafe.Server.Api.Contracts.Cats;
using CatCafe.Server.Api.Services;
using CatCafe.Server.Application.Cats.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Controllers;

[ApiController]
[Route("api/v1/cats")]
[Produces("application/json")]
public class CatsController : ControllerBase
{
    private readonly ICatService _catService;
    private readonly ICafeNotificationService _notificationService;

    public CatsController(ICatService catService, ICafeNotificationService notificationService)
    {
        _catService = catService;
        _notificationService = notificationService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Application.Cats.DTOs.CatDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCatAsync(
        [FromBody] CreateCatRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = Guid.Empty; // Extracted from Auth Context in production
        var appRequest = new Application.Cats.DTOs.CreateCatRequest(
            request.Name,
            request.Gender,
            request.Breed,
            request.Color,
            request.Character
        );

        var result = await _catService.CreateCatAsync(userId, appRequest, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        await _notificationService.NotifyCatCreatedAsync(result.Value);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(IReadOnlyList<Application.Cats.DTOs.CatDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCatsAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = Guid.Empty;
        var result = await _catService.GetUserCatsAsync(userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Application.Cats.DTOs.CatDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCatByIdAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _catService.GetCatByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }

    [HttpPost("{id:guid}/feed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FeedCatAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = Guid.Empty;
        var result = await _catService.FeedCatAsync(id, userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        await _notificationService.NotifyCatFedAsync(id, userId);
        return Ok();
    }

    [HttpPost("{id:guid}/pet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PetCatAsync(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = Guid.Empty;
        var result = await _catService.PetCatAsync(id, userId, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        await _notificationService.NotifyCatPettedAsync(id, userId);
        return Ok();
    }
}
