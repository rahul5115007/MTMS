
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Application.Models.Administration;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/administration")]
[Authorize(Roles = "Admin")]
public class AdministrationController : ControllerBase
{
    private readonly IAdministrationService _administrationService;

    public AdministrationController(
        IAdministrationService administrationService)
    {
        _administrationService = administrationService;
    }

    // GET: api/v1/administration/users
    [HttpGet("users")]
    public async Task<ActionResult<List<AdministrationUserResponse>>>
        GetUsers()
    {
        try
        {
            var users = await _administrationService.GetUsersAsync();

            var response = users.Select(MapUser).ToList();

            return Ok(response);
        }
        catch (Exception ex)
        {
            return Problem(
                title: "Administration GetUsers diagnostic error",
                detail: ex.ToString(),
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    // GET: api/v1/administration/users/{id}
    [HttpGet("users/{id}")]
    public async Task<ActionResult<AdministrationUserResponse>>
        GetUserById(string id)
    {
        var result =
            await _administrationService.GetUserByIdAsync(id);

        if (!result.Succeeded)
        {
            return HandleError(result);
        }

        return Ok(MapUser(result.Data!));
    }

    // POST: api/v1/administration/users
    [HttpPost("users")]
    public async Task<ActionResult<AdministrationUserResponse>>
        CreateUser(CreateAdministrationUserRequest request)
    {
        var performedByUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(performedByUserId))
        {
            return Unauthorized();
        }

        var command = new CreateAdministrationUserCommand
        {
            FullName = request.FullName,
            Email = request.Email,
            Password = request.Password,
            Role = request.Role
        };

        var result =
            await _administrationService.CreateUserAsync(
                command,
                performedByUserId);

        if (!result.Succeeded)
        {
            return HandleError(result);
        }

        var response = MapUser(result.Data!);

        return CreatedAtAction(
            nameof(GetUserById),
            new
            {
                version = "1.0",
                id = response.Id
            },
            response);
    }

    // PUT: api/v1/administration/users/{id}/activate
    [HttpPut("users/{id}/activate")]
    public async Task<ActionResult<AdministrationUserResponse>>
        ActivateUser(string id)
    {
        return await ChangeUserStatus(id, true);
    }

    // PUT: api/v1/administration/users/{id}/deactivate
    [HttpPut("users/{id}/deactivate")]
    public async Task<ActionResult<AdministrationUserResponse>>
        DeactivateUser(string id)
    {
        return await ChangeUserStatus(id, false);
    }

    // GET: api/v1/administration/audit-logs
    [HttpGet("audit-logs")]
    public async Task<ActionResult<
        AdministrationPagedResponse<AdministrationAuditLogResponse>>>
        GetAuditLogs(
            [FromQuery] string? performedByEmail,
            [FromQuery] string? targetUserEmail,
            [FromQuery] string? action,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            [FromQuery, Range(1, 100)] int pageSize = 20)
    {
        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            return BadRequest(new
            {
                message = "FromDate cannot be later than ToDate."
            });
        }

        var result =
            await _administrationService.GetAuditLogsAsync(
                performedByEmail,
                targetUserEmail,
                action,
                fromDate,
                toDate,
                page,
                pageSize);

        var response =
            new AdministrationPagedResponse<AdministrationAuditLogResponse>
            {
                Items = result.Items.Select(MapAuditLog).ToList(),
                CurrentPage = result.CurrentPage,
                PageSize = result.PageSize,
                TotalRecords = result.TotalRecords,
                TotalPages = result.TotalPages
            };

        return Ok(response);
    }

    private async Task<ActionResult<AdministrationUserResponse>>
        ChangeUserStatus(string id, bool isActive)
    {
        var performedByUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(performedByUserId))
        {
            return Unauthorized();
        }

        var result =
            await _administrationService.SetUserActiveAsync(
                id,
                isActive,
                performedByUserId);

        if (!result.Succeeded)
        {
            return HandleError(result);
        }

        return Ok(MapUser(result.Data!));
    }

    private static AdministrationUserResponse MapUser(
        AdministrationUserDto user)
    {
        return new AdministrationUserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }

    private static AdministrationAuditLogResponse MapAuditLog(
        AdministrationAuditLogDto log)
    {
        return new AdministrationAuditLogResponse
        {
            Id = log.Id,
            PerformedByUserId = log.PerformedByUserId,
            PerformedByEmail = log.PerformedByEmail,
            TargetUserId = log.TargetUserId,
            TargetUserEmail = log.TargetUserEmail,
            Action = log.Action,
            Details = log.Details,
            PerformedAt = log.PerformedAt
        };
    }

    private ObjectResult HandleError<T>(
        AdministrationResult<T> result)
    {
        var error = new
        {
            code = result.ErrorCode,
            message = result.ErrorMessage,
            errors = result.Errors
        };

        return result.ErrorCode switch
        {
            "not_found" => NotFound(error),
            "duplicate_email" => Conflict(error),
            "already_active" => Conflict(error),
            "already_inactive" => Conflict(error),
            "last_active_admin" => Conflict(error),
            "self_deactivation" => Conflict(error),
            "invalid_role" => BadRequest(error),
            "identity_error" => BadRequest(error),
            _ => BadRequest(error)
        };
    }
}
