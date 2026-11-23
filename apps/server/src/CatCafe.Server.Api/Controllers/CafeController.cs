using CatCafe.Server.Api.Common;
using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cafe.Services;
using CatCafe.Server.Application.Cats.DTOs;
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
    [ProducesResponseType(typeof(CafeMapDto), StatusCodes.Status200OK)]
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
    [ProducesResponseType(typeof(IReadOnlyList<CatDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveCafeCatsAsync(
        [FromQuery] int? limit = null,
        [FromQuery] int? offset = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _cafeService.GetActiveCatsAsync(limit, offset, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return Ok(result.Value);
    }
}
