
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MTMS.Infrastructure.Identity;
using MTMS.Web.ViewModels;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MTMSDbContext _context;

    public UserManagementController(
        UserManager<ApplicationUser> userManager,
        MTMSDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    // Display all registered users
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var userList = new List<UserManagementViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            userList.Add(new UserManagementViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = string.Join(", ", roles),
                IsActive = user.IsActive
            });
        }

        return View(userList);
    }

    // Display Create User page
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel());
    }

    // Create new user
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (model.Role != "Admin" && model.Role != "Operator")
        {
            ModelState.AddModelError(
                nameof(model.Role),
                "Invalid role selected.");

            return View(model);
        }

        var existingUser = await _userManager.FindByEmailAsync(model.Email);

        if (existingUser != null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email is already registered.");

            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        await LogUserActionAsync(
            user.Id,
            user.Email ?? string.Empty,
            "User Created",
            $"New user created with role: {model.Role}");

        TempData["SuccessMessage"] = "User created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Deactivate user
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string id)
    {
        var currentUser = await _userManager.GetUserAsync(User);

        if (currentUser != null && currentUser.Id == id)
        {
            TempData["ErrorMessage"] =
                "You cannot deactivate your own account.";

            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            if (admins.Count(a => a.IsActive) <= 1)
            {
                TempData["ErrorMessage"] =
                    "The last active Admin cannot be deactivated.";

                return RedirectToAction(nameof(Index));
            }
        }

        if (!user.IsActive)
        {
            TempData["ErrorMessage"] = "This user is already inactive.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = false;

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            await _userManager.UpdateSecurityStampAsync(user);

            await LogUserActionAsync(
                user.Id,
                user.Email ?? string.Empty,
                "User Deactivated",
                "User account deactivated by administrator.");

            TempData["SuccessMessage"] = "User deactivated successfully.";
        }
        else
        {
            TempData["ErrorMessage"] =
                string.Join(", ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    // Activate user
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (user.IsActive)
        {
            TempData["ErrorMessage"] = "This user is already active.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = true;

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            await _userManager.UpdateSecurityStampAsync(user);

            await LogUserActionAsync(
                user.Id,
                user.Email ?? string.Empty,
                "User Activated",
                "User account activated by administrator.");

            TempData["SuccessMessage"] = "User activated successfully.";
        }
        else
        {
            TempData["ErrorMessage"] =
                string.Join(", ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    // Save user management audit record
    private async Task LogUserActionAsync(
        string targetUserId,
        string targetUserEmail,
        string action,
        string? details = null)
    {
        var performedBy = await _userManager.GetUserAsync(User);

        if (performedBy == null)
        {
            throw new InvalidOperationException(
                "Current administrator could not be identified.");
        }

        var auditLog = new UserAuditLog
        {
            PerformedByUserId = performedBy.Id,
            PerformedByEmail = performedBy.Email ?? string.Empty,
            TargetUserId = targetUserId,
            TargetUserEmail = targetUserEmail,
            Action = action,
            Details = details,
            PerformedAt = DateTime.UtcNow
        };

        _context.UserAuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();
    }



    public async Task<IActionResult> AuditLogs()
    {
        var connection = _context.Database.GetDbConnection();

        var totalRecords = await _context.UserAuditLogs
            .AsNoTracking()
            .CountAsync();

        var logs = await _context.UserAuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.PerformedAt)
            .ToListAsync();

        ViewBag.DatabaseName = connection.Database;
        ViewBag.ServerName = connection.DataSource;

        var model = new AuditLogViewModel
        {
            Logs = logs,
            TotalRecords = totalRecords,
            CurrentPage = 1,
            PageSize = 20,
            TotalPages = (int)Math.Ceiling(totalRecords / 20.0)
        };

        return View(model);
    }

}
