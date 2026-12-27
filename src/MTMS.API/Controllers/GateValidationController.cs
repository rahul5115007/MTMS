
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gate-validation")]
[Authorize(Roles = "Admin,Operator")]
public class GateValidationController : ControllerBase
{
    private readonly IGateValidationService _gateValidationService;

    public GateValidationController(
        IGateValidationService gateValidationService)
    {
        _gateValidationService = gateValidationService;
    }

    [HttpPost("validate")]
    public async Task<ActionResult<GateValidationResponse>> Validate(
        [FromBody] GateValidationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TokenNumber))
        {
            return BadRequest(new
            {
                message = "Token number is required."
            });
        }

        var isSuccessful =
            await _gateValidationService.ValidateAndUseTokenAsync(
                request.TokenNumber,
                request.GateStationId);

        var response = new GateValidationResponse
        {
            TokenNumber = request.TokenNumber.Trim(),
            GateStationId = request.GateStationId,
            IsSuccessful = isSuccessful,
            Message = isSuccessful
                ? "Token accepted. Gate opened successfully."
                : "Invalid, expired, already-used, or wrong-station token."
        };

        return Ok(response);
    }
}
