using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class StationRoutesController : Controller
{
    private readonly IStationRouteService _routeService;
    private readonly MTMSDbContext _context;

    public StationRoutesController(
        IStationRouteService routeService,
        MTMSDbContext context)
    {
        _routeService = routeService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var routes = await _routeService.GetAllRoutesAsync();

        return View(routes);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadStationsAsync();

        return View(new StationRoute
        {
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StationRoute route)
    {
        if (!ModelState.IsValid)
        {
            await LoadStationsAsync();
            return View(route);
        }

        try
        {
            await _routeService.AddRouteAsync(route);

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            await LoadStationsAsync();
            return View(route);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var route = await _routeService.GetRouteByIdAsync(id);

        if (route == null)
            return NotFound();

        await LoadStationsAsync();

        return View(route);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StationRoute route)
    {
        if (id != route.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await LoadStationsAsync();
            return View(route);
        }

        try
        {
            await _routeService.UpdateRouteAsync(route);

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            await LoadStationsAsync();
            return View(route);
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
            await _routeService.DeactivateRouteAsync(id);

            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private async Task LoadStationsAsync()
    {
        var stations = await _context.Stations
            .Where(s => s.IsActive)
            .OrderBy(s => s.StationName)
            .ToListAsync();

        ViewBag.Stations = new SelectList(
            stations,
            "Id",
            "StationName");
    }
}