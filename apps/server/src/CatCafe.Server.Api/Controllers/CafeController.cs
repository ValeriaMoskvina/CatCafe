using CatCafe.Server.Api.Common;
using CatCafe.Server.Api.Contracts.Cafe;
using CatCafe.Server.Application.Cafe.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatCafe.Server.Api.Controllers;

[ApiController]
[Route("api/v1/cafe")]
[Produces("application/json")]
public class CafeController : ControllerBase
{
    private readonly ICafeService _cafeService;

    public CafeController(ICafeService cafeService)
    {
        _cafeService = cafeService;
    }

    [HttpGet("map")]
    [ProducesResponseType(typeof(Application.Cafe.DTOs.CafeMapDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCafeMapAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _cafeService.GetCafeMapAsync(cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }

    [HttpGet("cats")]
    [ProducesResponseType(typeof(IReadOnlyList<Application.Cats.DTOs.CatDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveCafeCatsAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _cafeService.GetActiveCatsAsync(cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }
}
