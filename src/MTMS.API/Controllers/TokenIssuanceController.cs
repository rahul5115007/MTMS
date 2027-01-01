
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/token-issuance")]
[Authorize(Roles = "Admin,Operator")]
public class TokenIssuanceController : ControllerBase
{
    private readonly ITokenIssuanceService _tokenIssuanceService;

    public TokenIssuanceController(
        ITokenIssuanceService tokenIssuanceService)
    {
        _tokenIssuanceService = tokenIssuanceService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TokenIssuanceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> IssueToken(
        [FromBody] TokenIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        if (request.OriginStationId <= 0 ||
            request.DestinationStationId <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid station",
                Detail = "Origin and destination station IDs must be greater than zero.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.OriginStationId == request.DestinationStationId)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid journey",
                Detail = "Origin and destination stations must be different.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.JourneyDate == DateTime.MinValue ||
            request.JourneyDate == DateTime.MaxValue ||
            request.JourneyDate.Date != DateTime.Today)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid journey date",
                Detail = "Journey date must be today's date. Tokens are valid only on the date of issue.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (string.IsNullOrWhiteSpace(request.FareProduct))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid fare product",
                Detail = "Fare product is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        string fareProduct = request.FareProduct.Trim();

        if (!fareProduct.Equals(
                "Standard",
                StringComparison.OrdinalIgnoreCase) &&
            !fareProduct.Equals(
                "Airport Express",
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid fare product",
                Detail = "Supported fare products are Standard and Airport Express.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var token = await _tokenIssuanceService.IssueTokenAsync(
            request.OriginStationId,
            request.DestinationStationId,
            request.JourneyDate,
            fareProduct,
            cancellationToken);

        if (token == null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Token issuance failed",
                Detail = "No valid route, fare policy, or fare slab was found for the requested journey.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var response = new TokenIssuanceResponse
        {
            Id = token.Id,
            TokenNumber = token.TokenNumber,
            OriginStationId = token.OriginStationId,
            OriginStationName = token.OriginStationName,
            DestinationStationId = token.DestinationStationId,
            DestinationStationName = token.DestinationStationName,
            DistanceKm = token.DistanceKm,
            FareAmount = token.FareAmount,
            FareProduct = token.FareProduct,
            FarePolicyId = token.FarePolicyId,
            PolicyName = token.PolicyName,
            FareSlabId = token.FareSlabId,
            JourneyDate = token.JourneyDate,
            IssuedAt = token.IssuedAt,
            PaymentMethod = token.PaymentMethod,
            Status = token.Status
        };

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }
}
