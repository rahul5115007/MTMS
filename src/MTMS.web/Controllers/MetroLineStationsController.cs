using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

public class MetroLineStationsController : Controller
{
    private readonly IMetroLineService _metroLineService;
    private readonly IStationLineService _stationLineService;

    public MetroLineStationsController(
        IMetroLineService metroLineService,
        IStationLineService stationLineService)
    {
        _metroLineService = metroLineService;
        _stationLineService = stationLineService;
    }

    public async Task<IActionResult> Index(int? lineId)
    {
        var viewModel = new MetroLineStationsViewModel
        {
            AvailableLines = (await _metroLineService.GetAllLinesAsync())
                .Where(l => l.IsActive)
                .ToList()
        };

        if (lineId.HasValue)
        {
            var selectedLine = viewModel.AvailableLines
                .FirstOrDefault(l => l.Id == lineId.Value);

            if (selectedLine == null)
                return NotFound();

            viewModel.SelectedLineId = selectedLine.Id;
            viewModel.SelectedLineName = selectedLine.LineName;

            viewModel.Stations =
                await _stationLineService.GetStationsByLineAsync(lineId.Value);
        }

        return View(viewModel);
    }
}