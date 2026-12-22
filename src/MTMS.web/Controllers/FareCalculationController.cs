using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

public class FareCalculationController : Controller
{
    private readonly IFareCalculationService _fareCalculationService;
    private readonly MTMSDbContext _context;

    public FareCalculationController(
        IFareCalculationService fareCalculationService,
        MTMSDbContext context)
    {
        _fareCalculationService = fareCalculationService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new FareCalculationViewModel();

        await LoadStationsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(
        FareCalculationViewModel model)
    {
        await LoadStationsAsync(model);

        if (model.OriginStationId <= 0 ||
            model.DestinationStationId <= 0)
        {
            model.ErrorMessage = "Please select both stations.";
            return View("Index", model);
        }

        var result = await _fareCalculationService.CalculateFareAsync(
            model.OriginStationId,
            model.DestinationStationId,
            model.JourneyDate,
            model.FareProduct);

        if (result == null)
        {
            model.ErrorMessage =
                "No valid route, fare policy, or fare slab was found.";

            return View("Index", model);
        }

        model.Result = result;

        return View("Index", model);
    }

    private async Task LoadStationsAsync(
        FareCalculationViewModel model)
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