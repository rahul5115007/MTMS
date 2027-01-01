
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Web.ViewModels;

namespace MTMS.Web.Controllers;

[Authorize]
public class SessionsController : Controller
{
    private readonly IUserSessionService _userSessionService;

    public SessionsController(
        IUserSessionService userSessionService)
    {
        _userSessionService = userSessionService;
    }

    // GET: /Sessions
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var currentSessionIdValue =
            User.FindFirstValue("mtms_session_id");

        Guid.TryParse(
            currentSessionIdValue,
            out var currentSessionId);

        var sessions =
            await _userSessionService.GetUserSessionsAsync(
                userId,
                HttpContext.RequestAborted);

        var now = DateTime.UtcNow;

        var activeSessions = sessions
            .Where(session =>
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > now)
            .Select(session => new UserSessionViewModel
            {
                Id = session.Id,
                AuthenticationType = session.AuthenticationType,
                LoginMethod = session.LoginMethod,
                IpAddress = session.IpAddress,
                Browser = session.Browser,
                OperatingSystem = session.OperatingSystem,
                CreatedAtUtc = session.CreatedAtUtc,
                LastActivityAtUtc = session.LastActivityAtUtc,
                ExpiresAtUtc = session.ExpiresAtUtc,
                IsCurrentSession = session.Id == currentSessionId
            })
            .OrderByDescending(session => session.CreatedAtUtc)
            .ToList();

        return View(activeSessions);
    }

    // POST: /Sessions/Revoke
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var currentSessionIdValue =
            User.FindFirstValue("mtms_session_id");

        if (Guid.TryParse(currentSessionIdValue, out var currentSessionId)
            && id == currentSessionId)
        {
            TempData["ErrorMessage"] =
                "You cannot revoke your current session using this action.";

            return RedirectToAction(nameof(Index));
        }

        var revoked =
            await _userSessionService.RevokeSessionAsync(
                id,
                userId,
                HttpContext.RequestAborted);

        TempData[revoked ? "SuccessMessage" : "ErrorMessage"] =
            revoked
                ? "Session revoked successfully."
                : "Session could not be revoked.";

        return RedirectToAction(nameof(Index));
    }

    // POST: /Sessions/RevokeAllOtherSessions
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeAllOtherSessions()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var currentSessionIdValue =
            User.FindFirstValue("mtms_session_id");

        if (!Guid.TryParse(currentSessionIdValue, out var currentSessionId))
        {
            TempData["ErrorMessage"] =
                "Current session could not be identified.";

            return RedirectToAction(nameof(Index));
        }

        await _userSessionService.RevokeAllSessionsAsync(
            userId,
            exceptSessionId: currentSessionId,
            cancellationToken: HttpContext.RequestAborted);

        TempData["SuccessMessage"] =
            "All other sessions have been revoked.";

        return RedirectToAction(nameof(Index));
    }
}
