
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class StationLineAssignmentsController : Controller
{
    private readonly IStationLineService _stationLineService;
    private readonly IStationService _stationService;
    private readonly IMetroLineService _metroLineService;

    public StationLineAssignmentsController(
        IStationLineService stationLineService,
        IStationService stationService,
        IMetroLineService metroLineService)
    {
        _stationLineService = stationLineService;
        _stationService = stationService;
        _metroLineService = metroLineService;
    }

    public async Task<IActionResult> Index()
    {
        var stations =
            await _stationLineService.GetAllStationsWithLinesAsync();

        return View(stations);
    }

    [HttpGet]
    public async Task<IActionResult> Assign(int id)
    {
        var station =
            await _stationLineService.GetStationWithLinesAsync(id);

        if (station == null)
            return NotFound();

        var availableLines =
            await _metroLineService.GetAllLinesAsync();

        var viewModel = new StationLineAssignmentViewModel
        {
            StationId = station.Id,
            StationName = station.StationName,
            StationCode = station.StationCode,

            AvailableLines = availableLines
                .Where(l => l.IsActive)
                .ToList(),

            SelectedLineIds = station.StationLines
                .Where(sl => sl.MetroLine.IsActive)
                .Select(sl => sl.MetroLineId)
                .ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
        StationLineAssignmentViewModel viewModel)
    {
        try
        {
            await _stationLineService.AssignLinesToStationAsync(
                viewModel.StationId,
                viewModel.SelectedLineIds);

            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            var station = await _stationLineService
                .GetStationWithLinesAsync(viewModel.StationId);

            if (station == null)
                return NotFound();

            viewModel.StationName = station.StationName;
            viewModel.StationCode = station.StationCode;
            viewModel.AvailableLines = (await _metroLineService
                .GetAllLinesAsync())
                .Where(l => l.IsActive)
                .ToList();

            return View(viewModel);
        }
    }
}
