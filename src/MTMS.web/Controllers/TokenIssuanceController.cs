
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MTMS.Application.Interfaces;
using MTMS.Infrastructure.Data;
using MTMS.Web.ViewModels;


namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin,Operator")]
public class TokenIssuanceController : Controller
{
    private readonly ITokenIssuanceService _tokenIssuanceService;
    private readonly MTMSDbContext _context;

    public TokenIssuanceController(
        ITokenIssuanceService tokenIssuanceService,
        MTMSDbContext context)
    {
        _tokenIssuanceService = tokenIssuanceService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new TokenIssuanceViewModel();

        await LoadStationsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(
        TokenIssuanceViewModel model)
    {
        await LoadStationsAsync(model);

        if (model.OriginStationId <= 0 ||
            model.DestinationStationId <= 0)
        {
            model.ErrorMessage =
                "Please select both origin and destination stations.";

            return View("Index", model);
        }

        if (model.OriginStationId == model.DestinationStationId)
        {
            model.ErrorMessage =
                "Origin and destination stations cannot be the same.";

            return View("Index", model);
        }

        if (model.JourneyDate.Date != DateTime.Today)
        {
            model.ErrorMessage =
                "For Release 1, journey date must be today's date. Tokens are valid only on the date of issue.";

            return View("Index", model);
        }

        if (model.FareProduct != "Standard" &&
            model.FareProduct != "Airport Express")
        {
            model.ErrorMessage = "Invalid fare product.";

            return View("Index", model);
        }

        var token = await _tokenIssuanceService.IssueTokenAsync(
            model.OriginStationId,
            model.DestinationStationId,
            model.JourneyDate,
            model.FareProduct);

        if (token == null)
        {
            model.ErrorMessage =
                "Token could not be issued. Please check the route, fare policy and fare slab.";

            return View("Index", model);
        }

        model.IssuedToken = token;

        return View("Index", model);
    }

    private async Task LoadStationsAsync(
        TokenIssuanceViewModel model)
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
