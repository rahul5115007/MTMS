
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using MTMS.Application.Interfaces;
using MTMS.Application.Models.Administration;
using MTMS.Domain.Entities;
using MTMS.Infrastructure.Data;
using MTMS.Infrastructure.Identity;

namespace MTMS.Infrastructure.Services;

public class AdministrationService : IAdministrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MTMSDbContext _context;

    public AdministrationService(
        UserManager<ApplicationUser> userManager,
        MTMSDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    // Get all users with their roles.
    public async Task<List<AdministrationUserDto>> GetUsersAsync()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync();

        var userRoles = await (
            from userRole in _context.UserRoles.AsNoTracking()
            join role in _context.Roles.AsNoTracking()
                on userRole.RoleId equals role.Id
            select new
            {
                userRole.UserId,
                RoleName = role.Name
            }
        ).ToListAsync();

        var rolesByUserId = userRoles
            .GroupBy(x => x.UserId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Where(x => x.RoleName != null)
                    .Select(x => x.RoleName!)
                    .ToList());

        return users
            .Select(user =>
            {
                rolesByUserId.TryGetValue(
                    user.Id,
                    out var roles);

                return MapUser(
                    user,
                    roles ?? Enumerable.Empty<string>());
            })
            .ToList();
    }

    // Get one user by ID.
    public async Task<AdministrationResult<AdministrationUserDto>>
        GetUserByIdAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
        {
            return Failure<AdministrationUserDto>(
                "not_found",
                "User was not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Success(MapUser(user, roles));
    }

    // Create a new Admin or Operator.
    public async Task<AdministrationResult<AdministrationUserDto>>
        CreateUserAsync(
            CreateAdministrationUserCommand command,
            string performedByUserId)
    {
        var fullName = command.FullName.Trim();
        var email = command.Email.Trim();
        var role = command.Role.Trim();

        if (role != "Admin" && role != "Operator")
        {
            return Failure<AdministrationUserDto>(
                "invalid_role",
                "Only Admin and Operator roles are allowed.");
        }

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            return Failure<AdministrationUserDto>(
                "duplicate_email",
                "This email is already registered.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(
            user,
            command.Password);

        if (!createResult.Succeeded)
        {
            return IdentityFailure<AdministrationUserDto>(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return IdentityFailure<AdministrationUserDto>(roleResult);
        }

        await LogUserActionAsync(
            performedByUserId,
            user.Id,
            email,
            "User Created",
            $"New user created with role: {role}");

        return Success(MapUser(user, new[] { role }));
    }

    // Activate or deactivate a user.
    public async Task<AdministrationResult<AdministrationUserDto>>
        SetUserActiveAsync(
            string targetUserId,
            bool isActive,
            string performedByUserId)
    {
        var user = await _userManager.FindByIdAsync(targetUserId);

        if (user == null)
        {
            return Failure<AdministrationUserDto>(
                "not_found",
                "User was not found.");
        }

        if (!isActive && targetUserId == performedByUserId)
        {
            return Failure<AdministrationUserDto>(
                "self_deactivation",
                "You cannot deactivate your own account.");
        }

        if (user.IsActive == isActive)
        {
            return Failure<AdministrationUserDto>(
                isActive ? "already_active" : "already_inactive",
                isActive
                    ? "This user is already active."
                    : "This user is already inactive.");
        }

        if (!isActive &&
            await _userManager.IsInRoleAsync(user, "Admin"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            var activeAdminCount = admins.Count(admin => admin.IsActive);

            if (activeAdminCount <= 1)
            {
                return Failure<AdministrationUserDto>(
                    "last_active_admin",
                    "The last active Admin cannot be deactivated.");
            }
        }

        user.IsActive = isActive;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            return IdentityFailure<AdministrationUserDto>(updateResult);
        }

        var stampResult =
            await _userManager.UpdateSecurityStampAsync(user);

        if (!stampResult.Succeeded)
        {
            return IdentityFailure<AdministrationUserDto>(stampResult);
        }

        var action = isActive
            ? "User Activated"
            : "User Deactivated";

        var details = isActive
            ? "User account activated by administrator."
            : "User account deactivated by administrator.";

        await LogUserActionAsync(
            performedByUserId,
            user.Id,
            user.Email ?? string.Empty,
            action,
            details);

        var roles = await _userManager.GetRolesAsync(user);

        return Success(MapUser(user, roles));
    }

    // Get filtered and paginated audit logs.
    public async Task<PagedResult<AdministrationAuditLogDto>>
        GetAuditLogsAsync(
            string? performedByEmail,
            string? targetUserEmail,
            string? action,
            DateTime? fromDate,
            DateTime? toDate,
            int page,
            int pageSize)
    {
        var query = _context.UserAuditLogs
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(performedByEmail))
        {
            var value = performedByEmail.Trim();

            query = query.Where(x =>
                x.PerformedByEmail.Contains(value));
        }

        if (!string.IsNullOrWhiteSpace(targetUserEmail))
        {
            var value = targetUserEmail.Trim();

            query = query.Where(x =>
                x.TargetUserEmail.Contains(value));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var value = action.Trim();

            query = query.Where(x =>
                x.Action.Contains(value));
        }

        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;

            query = query.Where(x =>
                x.PerformedAt >= startDate);
        }

        if (toDate.HasValue)
        {
            var endDateExclusive = toDate.Value.Date.AddDays(1);

            query = query.Where(x =>
                x.PerformedAt < endDateExclusive);
        }

        var totalRecords = await query.CountAsync();

        var logs = await query
            .OrderByDescending(x => x.PerformedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AdministrationAuditLogDto
            {
                Id = x.Id,
                PerformedByUserId = x.PerformedByUserId,
                PerformedByEmail = x.PerformedByEmail,
                TargetUserId = x.TargetUserId,
                TargetUserEmail = x.TargetUserEmail,
                Action = x.Action,
                Details = x.Details,
                PerformedAt = x.PerformedAt
            })
            .ToListAsync();

        return new PagedResult<AdministrationAuditLogDto>
        {
            Items = logs,
            CurrentPage = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize)
        };
    }

    // Write an audit record.
    private async Task LogUserActionAsync(
        string performedByUserId,
        string targetUserId,
        string targetUserEmail,
        string action,
        string? details)
    {
        var performedBy = await _userManager.FindByIdAsync(
            performedByUserId);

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

    // Map Identity user to Application DTO.
    private static AdministrationUserDto MapUser(
        ApplicationUser user,
        IEnumerable<string> roles)
    {
        return new AdministrationUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = string.Join(", ", roles),
            IsActive = user.IsActive
        };
    }

    private static AdministrationResult<T> Success<T>(T data)
    {
        return new AdministrationResult<T>
        {
            Succeeded = true,
            Data = data
        };
    }

    private static AdministrationResult<T> Failure<T>(
        string errorCode,
        string errorMessage)
    {
        return new AdministrationResult<T>
        {
            Succeeded = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };
    }

    private static AdministrationResult<T> IdentityFailure<T>(
        IdentityResult result)
    {
        return new AdministrationResult<T>
        {
            Succeeded = false,
            ErrorCode = "identity_error",
            ErrorMessage = "The Identity operation could not be completed.",
            Errors = result.Errors
                .Select(error => error.Description)
                .ToList()
        };
    }
}
