
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class StationsController : Controller
{
    private readonly IStationService _stationService;

    public StationsController(IStationService stationService)
    {
        _stationService = stationService;
    }

    //public async Task<IActionResult> Index()
    //{
    //    var stations = await _stationService.GetAllStationsAsync();

    //    return View(stations);
    //}

    public async Task<IActionResult> Index(string? searchTerm)
    {
        var stations = string.IsNullOrWhiteSpace(searchTerm)
            ? await _stationService.GetAllStationsAsync()
            : await _stationService.SearchStationsAsync(searchTerm.Trim());

        ViewBag.SearchTerm = searchTerm;

        return View(stations);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    //[HttpPost]
    //[ValidateAntiForgeryToken]
    //public async Task<IActionResult> Create(Station station)
    //{
    //    if (!ModelState.IsValid)
    //    {
    //        return View(station);
    //    }

    //    await _stationService.AddStationAsync(station);
    //    return RedirectToAction(nameof(Index));
    //}

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Station station)
    {
        if (!ModelState.IsValid)
        {
            return View(station);
        }

        try
        {
            await _stationService.AddStationAsync(station);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("StationCode", ex.Message);
            return View(station);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var station = await _stationService.GetStationByIdAsync(id);

        if (station == null)
            return NotFound();

        return View(station);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Station station)
    {
        if (id != station.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(station);

        var existingStation = await _stationService.GetStationByIdAsync(id);

        if (existingStation == null)
            return NotFound();

        await _stationService.UpdateStationAsync(station);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _stationService.DeactivateStationAsync(id);

        return RedirectToAction(nameof(Index));
    }

}
