
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/holidays")]
[Authorize(Roles = "Admin,Operator")]
public class HolidayCalendarController : ControllerBase
{
    private readonly IHolidayCalendarService _holidayService;

    public HolidayCalendarController(
        IHolidayCalendarService holidayService)
    {
        _holidayService = holidayService;
    }

    [HttpGet]
    public async Task<ActionResult<List<HolidayCalendarResponse>>> GetAllHolidays(
        CancellationToken cancellationToken)
    {
        var holidays = await _holidayService.GetAllHolidaysAsync(
            cancellationToken);

        return Ok(holidays.Select(MapToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HolidayCalendarResponse>> GetHolidayById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Holiday ID must be greater than zero."
            });
        }

        var holiday = await _holidayService.GetHolidayByIdAsync(
            id,
            cancellationToken);

        if (holiday == null)
        {
            return NotFound(new
            {
                message = "Holiday not found."
            });
        }

        return Ok(MapToResponse(holiday));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<HolidayCalendarResponse>> CreateHoliday(
        [FromBody] CreateHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var holiday = new HolidayCalendar
        {
            HolidayName = request.HolidayName,
            HolidayDate = request.HolidayDate,
            HolidayType = request.HolidayType,
            IsActive = request.IsActive
        };

        try
        {
            await _holidayService.AddHolidayAsync(
                holiday,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdHoliday = await _holidayService.GetHolidayByIdAsync(
            holiday.Id,
            cancellationToken);

        if (createdHoliday == null)
        {
            return Problem(
                detail: "The holiday was created but could not be retrieved.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(
            nameof(GetHolidayById),
            new { version = "1.0", id = createdHoliday.Id },
            MapToResponse(createdHoliday));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateHoliday(
        int id,
        [FromBody] UpdateHolidayRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Holiday ID must be greater than zero."
            });
        }

        var holiday = new HolidayCalendar
        {
            Id = id,
            HolidayName = request.HolidayName,
            HolidayDate = request.HolidayDate,
            HolidayType = request.HolidayType,
            IsActive = request.IsActive
        };

        try
        {
            await _holidayService.UpdateHolidayAsync(
                holiday,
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

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateHoliday(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Holiday ID must be greater than zero."
            });
        }

        try
        {
            await _holidayService.DeactivateHolidayAsync(
                id,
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

        return NoContent();
    }

    private static HolidayCalendarResponse MapToResponse(
        HolidayCalendar holiday)
    {
        return new HolidayCalendarResponse
        {
            Id = holiday.Id,
            HolidayName = holiday.HolidayName,
            HolidayDate = holiday.HolidayDate,
            HolidayType = holiday.HolidayType,
            IsActive = holiday.IsActive
        };
    }
}
