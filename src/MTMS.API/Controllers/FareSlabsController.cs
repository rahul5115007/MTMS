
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

    // GET: api/v1/fare-slabs/policy/2
    [HttpGet("policy/{farePolicyId:int}")]
    public async Task<IActionResult> GetSlabsByPolicy(int farePolicyId)
    {
        if (farePolicyId <= 0)
        {
            return BadRequest(new
            {
                message = "A valid fare policy ID is required."
            });
        }

        var slabs = await _fareSlabService.GetSlabsByPolicyAsync(
            farePolicyId);

        var response = slabs.Select(MapToResponse).ToList();

        return Ok(response);
    }

    // GET: api/v1/fare-slabs/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSlabById(int id)
    {
        var slab = await _fareSlabService.GetSlabByIdAsync(id);

        if (slab == null)
        {
            return NotFound(new
            {
                message = "Fare slab not found."
            });
        }

        return Ok(MapToResponse(slab));
    }

    // POST: api/v1/fare-slabs
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateSlab(
        [FromBody] CreateFareSlabRequest request)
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
            await _fareSlabService.AddSlabAsync(slab);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdSlab = await _fareSlabService.GetSlabByIdAsync(
            slab.Id);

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

    // PUT: api/v1/fare-slabs/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSlab(
        int id,
        [FromBody] UpdateFareSlabRequest request)
    {
        var existingSlab = await _fareSlabService.GetSlabByIdAsync(id);

        if (existingSlab == null)
        {
            return NotFound(new
            {
                message = "Fare slab not found."
            });
        }

        var slab = new FareSlab
        {
            Id = id,
            FarePolicyId = existingSlab.FarePolicyId,
            MinimumDistanceKm = request.MinimumDistanceKm,
            MaximumDistanceKm = request.MaximumDistanceKm,
            WeekdayFare = request.WeekdayFare,
            SundayHolidayFare = request.SundayHolidayFare
        };

        try
        {
            await _fareSlabService.UpdateSlabAsync(slab);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    // DELETE: api/v1/fare-slabs/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSlab(int id)
    {
        try
        {
            await _fareSlabService.DeleteSlabAsync(id);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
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
