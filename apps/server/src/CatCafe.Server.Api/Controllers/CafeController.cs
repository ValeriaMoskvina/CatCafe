using CatCafe.Contracts;
using CatCafe.Server.Api.Common;
using CatCafe.Server.Api.Filters;
using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cafe.Services;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Infrastructure.Persistence;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    [HttpPost("sync-cats")]
    [InternalApiKey]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SyncCatsAsync(
        [FromServices] CatCafeDbContext dbContext,
        [FromServices] IPublishEndpoint publishEndpoint,
        CancellationToken cancellationToken = default)
    {
        var aliveCats = await dbContext.Cats
            .AsNoTracking()
            .Where(c => c.State.Health > 0 && (c.State.DeathTime == default || c.State.DeathTime > DateTimeOffset.UtcNow))
            .ToListAsync(cancellationToken);

        foreach (var cat in aliveCats)
        {
            var integrationEvent = CatSyncEventFactory.Create(cat);

            await publishEndpoint.Publish(integrationEvent, ctx => ctx.SetRoutingKey(EventRoutingKeys.CatCreated), cancellationToken);
        }

        return Ok(new { Count = aliveCats.Count, Status = "Synchronized" });
    }
}
