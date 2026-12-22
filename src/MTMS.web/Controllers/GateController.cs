
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin,Operator")]
public class GateController : Controller
{
    private readonly IGateValidationService _gateValidationService;
    private readonly MTMSDbContext _context;

    public GateController(
        IGateValidationService gateValidationService,
        MTMSDbContext context)
    {
        _gateValidationService = gateValidationService;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await LoadStationsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validate(
        string tokenNumber,
        int gateStationId)
    {
        await LoadStationsAsync();

        if (string.IsNullOrWhiteSpace(tokenNumber))
        {
            ViewBag.Message = "Please enter a token number.";
            ViewBag.IsSuccess = false;
            return View("Index");
        }

        if (gateStationId <= 0)
        {
            ViewBag.Message = "Please select a gate station.";
            ViewBag.IsSuccess = false;
            return View("Index");
        }

        var isValid = await _gateValidationService
            .ValidateAndUseTokenAsync(tokenNumber, gateStationId);

        ViewBag.TokenNumber = tokenNumber;
        ViewBag.IsSuccess = isValid;

        ViewBag.Message = isValid
            ? "ACCESS GRANTED - Token accepted. Gate opened successfully."
            : "ACCESS DENIED - Invalid, expired, already-used, or wrong-station token.";

        return View("Index");
    }

    private async Task LoadStationsAsync()
    {
        ViewBag.Stations = await _context.Stations
            .Where(s => s.IsActive)
            .OrderBy(s => s.StationName)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.StationName
            })
            .ToListAsync();
    }
}
