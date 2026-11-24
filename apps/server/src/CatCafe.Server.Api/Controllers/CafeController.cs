using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Api.Common;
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
    [ProducesResponseType(StatusCodes.Status200OK)]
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
            var integrationEvent = new CatCreatedIntegrationEvent(
                EventId: Guid.NewGuid(),
                CatId: cat.Id,
                OwnerId: cat.OwnerId,
                Name: cat.Name,
                Breed: cat.Breed.ToString(),
                CoatColor: cat.Color.ToString(),
                Gender: cat.Gender.ToString(),
                Character: cat.Character.Type.ToString(),
                Coefficients: new CatCoefficientsDto(
                    cat.Coefficients.Tactility,
                    cat.Coefficients.Happiness,
                    cat.Coefficients.Satiety),
                InitialPosition: new PositionDto(
                    cat.CurrentPosition.X,
                    cat.CurrentPosition.Y),
                OccurredOn: cat.Birthday);

            await publishEndpoint.Publish(integrationEvent, ctx => ctx.SetRoutingKey(EventRoutingKeys.CatCreated), cancellationToken);
        }

        return Ok(new { Count = aliveCats.Count, Status = "Synchronized" });
    }
}
