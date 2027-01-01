
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/fare-slabs")]
[Authorize(Roles = "Admin,Operator")]
public class FareSlabsController : ControllerBase
{
    private readonly IFareSlabService _fareSlabService;

    public FareSlabsController(IFareSlabService fareSlabService)
    {
        _fareSlabService = fareSlabService;
    }

    [HttpGet("policy/{farePolicyId:int}")]
    public async Task<IActionResult> GetSlabsByPolicy(
        int farePolicyId,
        CancellationToken cancellationToken)
    {
        if (farePolicyId <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var slabs = await _fareSlabService.GetSlabsByPolicyAsync(
            farePolicyId,
            cancellationToken);

        var response = slabs.Select(MapToResponse).ToList();

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSlabById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare slab ID is required."
            });
        }

        var slab = await _fareSlabService.GetSlabByIdAsync(
            id,
            cancellationToken);

        if (slab == null)
        {
            return NotFound(new
            {
                message = "Fare slab not found."
            });
        }

        return Ok(MapToResponse(slab));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateSlab(
        [FromBody] CreateFareSlabRequest request,
        CancellationToken cancellationToken)
    {
        var slab = new FareSlab
        {
            FarePolicyId = request.FarePolicyId,
            MinimumDistanceKm = request.MinimumDistanceKm,
            MaximumDistanceKm = request.MaximumDistanceKm,
            WeekdayFare = request.WeekdayFare,
            SundayHolidayFare = request.SundayHolidayFare
        };

        try
        {
            await _fareSlabService.AddSlabAsync(
                slab,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdSlab = await _fareSlabService.GetSlabByIdAsync(
            slab.Id,
            cancellationToken);

        if (createdSlab == null)
        {
            return Problem(
                detail: "The fare slab was created but could not be retrieved.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(
            nameof(GetSlabById),
            new { version = "1.0", id = createdSlab.Id },
            MapToResponse(createdSlab));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSlab(
        int id,
        [FromBody] UpdateFareSlabRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare slab ID is required."
            });
        }

        var slab = new FareSlab
        {
            Id = id,
            MinimumDistanceKm = request.MinimumDistanceKm,
            MaximumDistanceKm = request.MaximumDistanceKm,
            WeekdayFare = request.WeekdayFare,
            SundayHolidayFare = request.SundayHolidayFare
        };

        try
        {
            await _fareSlabService.UpdateSlabAsync(
                slab,
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSlab(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare slab ID is required."
            });
        }

        try
        {
            await _fareSlabService.DeleteSlabAsync(
                id,
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return NoContent();
    }

    private static FareSlabResponse MapToResponse(FareSlab slab)
    {
        return new FareSlabResponse
        {
            Id = slab.Id,
            FarePolicyId = slab.FarePolicyId,
            MinimumDistanceKm = slab.MinimumDistanceKm,
            MaximumDistanceKm = slab.MaximumDistanceKm,
            WeekdayFare = slab.WeekdayFare,
            SundayHolidayFare = slab.SundayHolidayFare
        };
    }
}
