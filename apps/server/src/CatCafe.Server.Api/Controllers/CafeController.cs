using System.Security.Cryptography;
using System.Text;
using CatCafe.Contracts;
using CatCafe.Server.Api.Common;
using CatCafe.Server.Application.Cafe.DTOs;
using CatCafe.Server.Application.Cafe.Services;
using CatCafe.Server.Application.Cats.DTOs;
using CatCafe.Server.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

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
            return result.ToProblemDetails(HttpContext);
        }

        return Ok(result.Value);
    }

    [HttpGet("cats")]
    [ProducesResponseType(typeof(IReadOnlyList<CatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetActiveCafeCatsAsync(
        [FromQuery] int? limit = null,
        [FromQuery] int? offset = null,
        CancellationToken cancellationToken = default)
    {
        const int maxLimit = 1000;
        var failures = new List<ValidationFailure>();

        if (limit is <= 0 or > maxLimit)
        {
            failures.Add(new ValidationFailure("limit", $"Параметр limit должен быть от 1 до {maxLimit}."));
        }

        if (offset < 0)
        {
            failures.Add(new ValidationFailure("offset", "Параметр offset не может быть отрицательным."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        var result = await _cafeService.GetActiveCatsAsync(limit, offset, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails(HttpContext);
        }

        return Ok(result.Value);
    }

    [HttpPost("sync-cats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SyncCatsAsync(
        [FromServices] CatCafeDbContext dbContext,
        [FromServices] IPublishEndpoint publishEndpoint,
        [FromServices] IConfiguration configuration,
        [FromServices] IHostEnvironment environment,
        CancellationToken cancellationToken = default)
    {
        var configuredKey = configuration["InternalAuth:ApiKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            var providedKey = Request.Headers["X-Internal-Api-Key"].ToString();
            var expectedBytes = Encoding.UTF8.GetBytes(configuredKey);
            var providedBytes = Encoding.UTF8.GetBytes(providedKey);
            if (expectedBytes.Length != providedBytes.Length ||
                !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
            {
                return Unauthorized();
            }
        }
        else if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
        {
            return Unauthorized();
        }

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
