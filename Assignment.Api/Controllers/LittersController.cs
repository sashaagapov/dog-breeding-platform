using Assignment.Api.DTOs;
using Assignment.Api.Entities;
using Assignment.Api.Exceptions;
using Assignment.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LittersController(ILitterService litterService) : ControllerBase
{
    private const string BreederIdHeader = "X-Breeder-Id";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LitterResponse>>> GetAll(
        [FromQuery] LitterStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var breederId = GetBreederIdFromHeader();
        var litters = await litterService.GetLittersAsync(breederId, status, pageNumber, pageSize, cancellationToken);

        return Ok(litters.Select(ToResponse).ToList());
    }

    [HttpPost("{litterId:int}/publish")]
    public async Task<IActionResult> Publish(int litterId, CancellationToken cancellationToken = default)
    {
        var breederId = GetBreederIdFromHeader();

        await litterService.PublishAsync(litterId, breederId, cancellationToken);

        return NoContent();
    }

    private int GetBreederIdFromHeader()
    {
        if (!Request.Headers.TryGetValue(BreederIdHeader, out var headerValue) ||
            !int.TryParse(headerValue, out var breederId) ||
            breederId <= 0)
        {
            throw new ValidationException($"{BreederIdHeader} header is required and must be a positive integer.");
        }

        return breederId;
    }

    private static LitterResponse ToResponse(Litter litter)
    {
        return new LitterResponse
        {
            Id = litter.Id,
            BreederId = litter.BreederId,
            Status = litter.Status.ToString(),
            CreatedAt = litter.CreatedAt
        };
    }
}
