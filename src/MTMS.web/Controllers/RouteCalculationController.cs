using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MTMS.Web.Controllers;

public class RouteCalculationController : Controller
{
    private readonly IRouteCalculationService _routeCalculationService;
    private readonly MTMSDbContext _context;

    public RouteCalculationController(
        IRouteCalculationService routeCalculationService,
        MTMSDbContext context)
    {
        _routeCalculationService = routeCalculationService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new RouteCalculationViewModel();

        await LoadStationsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(RouteCalculationViewModel model)
    {
        await LoadStationsAsync(model);

        var result = await _routeCalculationService
            .CalculateShortestRouteAsync(
                model.OriginStationId,
                model.DestinationStationId);

        if (result == null)
        {
            model.ErrorMessage =
                "No available route found between the selected stations.";

            return View("Index", model);
        }

        model.Result = result;

        return View("Index", model);
    }

    private async Task LoadStationsAsync(RouteCalculationViewModel model)
    {
        var stations = await _context.Stations
            .Where(s => s.IsActive)
            .OrderBy(s => s.StationName)
            .ToListAsync();

        model.Stations = stations.Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = s.StationName
        }).ToList();
    }
}