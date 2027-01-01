
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SecurityController : Controller
{
    private readonly ISecurityEventService _securityEventService;

    public SecurityController(
        ISecurityEventService securityEventService)
    {
        _securityEventService = securityEventService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        bool? isResolved = null,
        CancellationToken cancellationToken = default)
    {
        var events = await _securityEventService.GetEventsAsync(
            isResolved,
            cancellationToken);

        var model = events.Select(item => new SecurityEventViewModel
        {
            Id = item.Id,
            UserId = item.UserId,
            Email = item.Email,
            EventType = item.EventType,
            Description = item.Description,
            IpAddress = item.IpAddress,
            Browser = item.Browser,
            OperatingSystem = item.OperatingSystem,
            OccurredAtUtc = item.OccurredAtUtc,
            IsResolved = item.IsResolved,
            ResolvedAtUtc = item.ResolvedAtUtc
        }).ToList();

        ViewBag.IsResolved = isResolved;

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsResolved(
        long id,
        CancellationToken cancellationToken = default)
    {
        var result = await _securityEventService.MarkAsResolvedAsync(
            id,
            cancellationToken);

        if (!result)
        {
            TempData["ErrorMessage"] = "Security event was not found.";
        }
        else
        {
            TempData["SuccessMessage"] =
                "Security event marked as reviewed.";
        }

        return RedirectToAction(nameof(Index));
    }
}
