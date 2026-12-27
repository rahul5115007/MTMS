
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
    public async Task<ActionResult<List<HolidayCalendarResponse>>> GetAllHolidays()
    {
        var holidays = await _holidayService.GetAllHolidaysAsync();

        return Ok(holidays.Select(MapToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HolidayCalendarResponse>> GetHolidayById(
        int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Holiday ID must be greater than zero."
            });
        }

        var holiday = await _holidayService.GetHolidayByIdAsync(id);

        if (holiday == null)
        {
            return NotFound();
        }

        return Ok(MapToResponse(holiday));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<HolidayCalendarResponse>> CreateHoliday(
        [FromBody] CreateHolidayRequest request)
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
            await _holidayService.AddHolidayAsync(holiday);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var createdHoliday =
            await _holidayService.GetHolidayByIdAsync(holiday.Id);

        if (createdHoliday == null)
        {
            return Problem(
                detail : "The holiday was created but could not be retrieved.",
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
        [FromBody] UpdateHolidayRequest request)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Holiday ID must be greater than zero."
            });
        }

        var existingHoliday =
            await _holidayService.GetHolidayByIdAsync(id);

        if (existingHoliday == null)
        {
            return NotFound();
        }

        existingHoliday.HolidayName = request.HolidayName;
        existingHoliday.HolidayDate = request.HolidayDate;
        existingHoliday.HolidayType = request.HolidayType;
        existingHoliday.IsActive = request.IsActive;

        try
        {
            await _holidayService.UpdateHolidayAsync(existingHoliday);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateHoliday(int id)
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
            await _holidayService.DeactivateHolidayAsync(id);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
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
