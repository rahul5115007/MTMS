
using System.Security.Claims;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/mfa")]
[Authorize]
public class MfaController : ControllerBase
{
    private readonly IMfaEnrollmentService _enrollmentService;
    private readonly IMfaRecoveryCodeService _recoveryCodeService;

    public MfaController(
        IMfaEnrollmentService enrollmentService,
        IMfaRecoveryCodeService recoveryCodeService)
    {
        _enrollmentService = enrollmentService;
        _recoveryCodeService = recoveryCodeService;
    }

    [HttpPost("enrollment")]
    public async Task<IActionResult> BeginEnrollment(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(email))
        {
            return Unauthorized();
        }

        try
        {
            var setupUri = await _enrollmentService.BeginEnrollmentAsync(
                userId,
                email,
                cancellationToken);

            Response.Headers.CacheControl = "no-store";

            return Ok(new MfaEnrollmentResponse
            {
                SetupUri = setupUri
            });
        }
        catch (InvalidOperationException)
        {
            return Conflict(new ProblemDetails
            {
                Title = "MFA enrollment unavailable",
                Detail = "MFA enrollment cannot be started for this account.",
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpPost("enrollment/confirm")]
    public async Task<IActionResult> ConfirmEnrollment(
        [FromBody] ConfirmMfaEnrollmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var recoveryCodes =
            await _enrollmentService.ConfirmEnrollmentAsync(
                userId,
                request.Code,
                cancellationToken);

        if (recoveryCodes is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "MFA enrollment failed",
                Detail = "The authenticator code is invalid or enrollment is unavailable.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        Response.Headers.CacheControl = "no-store";

        return Ok(new ConfirmMfaEnrollmentResponse
        {
            Enabled = true,
            RecoveryCodes = recoveryCodes
        });
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var enabled = await _enrollmentService.IsEnabledAsync(
            userId,
            cancellationToken);

        var remainingCodes = enabled
            ? await _recoveryCodeService.GetRemainingCountAsync(
                userId,
                cancellationToken)
            : 0;

        Response.Headers.CacheControl = "no-store";

        return Ok(new MfaStatusResponse
        {
            Enabled = enabled,
            RemainingRecoveryCodes = remainingCodes
        });
    }

    [HttpPost("disable")]
    public async Task<IActionResult> DisableMfa(
        [FromBody] DisableMfaRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var disabled = await _enrollmentService.DisableAsync(
            userId,
            request.Code,
            cancellationToken);

        if (!disabled)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "MFA disable failed",
                Detail = "The authenticator code is invalid or MFA is not enabled.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(new
        {
            Message = "Authenticator MFA has been disabled."
        });
    }

    [HttpPost("recovery-codes/regenerate")]
    public async Task<IActionResult> RegenerateRecoveryCodes(
        [FromBody] RegenerateRecoveryCodesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var recoveryCodes = await _recoveryCodeService.RegenerateAsync(
            userId,
            request.AuthenticatorCode,
            cancellationToken);

        if (recoveryCodes is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Recovery code regeneration failed",
                Detail = "The authenticator code is invalid or MFA is not enabled.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        Response.Headers.CacheControl = "no-store";

        return Ok(new RegenerateRecoveryCodesResponse
        {
            RecoveryCodes = recoveryCodes
        });
    }
}
