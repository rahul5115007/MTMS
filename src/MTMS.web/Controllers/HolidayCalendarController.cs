using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class HolidayCalendarController : Controller
{
    private readonly IHolidayCalendarService _holidayService;

    public HolidayCalendarController(
        IHolidayCalendarService holidayService)
    {
        _holidayService = holidayService;
    }

    public async Task<IActionResult> Index()
    {
        var holidays = await _holidayService.GetAllHolidaysAsync();

        return View(holidays);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new HolidayCalendar
        {
            HolidayDate = DateTime.Today,
            HolidayType = "National",
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HolidayCalendar holiday)
    {
        if (!ModelState.IsValid)
            return View(holiday);

        try
        {
            await _holidayService.AddHolidayAsync(holiday);

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(holiday.HolidayDate), ex.Message);
            return View(holiday);
        }
    }
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var holiday = await _holidayService.GetHolidayByIdAsync(id);

        if (holiday == null)
            return NotFound();

        return View(holiday);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HolidayCalendar holiday)
    {
        if (id != holiday.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(holiday);

        try
        {
            await _holidayService.UpdateHolidayAsync(holiday);

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(holiday.HolidayDate), ex.Message);
            return View(holiday);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _holidayService.DeactivateHolidayAsync(id);

            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}