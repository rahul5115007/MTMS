using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;

namespace MTMS.Web.Controllers;

public class InterchangeStationsController : Controller
{
    private readonly IStationLineService _stationLineService;

    public InterchangeStationsController(
        IStationLineService stationLineService)
    {
        _stationLineService = stationLineService;
    }

    public async Task<IActionResult> Index()
    {
        var stations =
            await _stationLineService.GetInterchangeStationsAsync();

        return View(stations);
    }
}