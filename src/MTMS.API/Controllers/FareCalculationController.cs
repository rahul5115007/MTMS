
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs.FareCalculation;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/fare-calculation")]
[Authorize(Roles = "Admin,Operator")]
public class FareCalculationController : ControllerBase
{
    private readonly IFareCalculationService _fareCalculationService;

    public FareCalculationController(
        IFareCalculationService fareCalculationService)
    {
        _fareCalculationService = fareCalculationService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(FareCalculationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CalculateFare(
        [FromBody] FareCalculationRequest request,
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
            request.JourneyDate == DateTime.MaxValue)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid journey date",
                Detail = "A valid journey date is required.",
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
                Title = "Unsupported fare product",
                Detail = "Supported fare products are Standard and Airport Express.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await _fareCalculationService.CalculateFareAsync(
            request.OriginStationId,
            request.DestinationStationId,
            request.JourneyDate,
            fareProduct,
            cancellationToken);

        if (result == null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Fare calculation unavailable",
                Detail = "No valid route, fare policy, or fare slab was found for the requested journey.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var response = new FareCalculationResponse
        {
            OriginStationId = result.OriginStationId,
            DestinationStationId = result.DestinationStationId,
            TotalDistanceKm = result.TotalDistanceKm,
            FareAmount = result.FareAmount,
            FareProduct = result.FareProduct,
            PolicyName = result.PolicyName,
            FareCategory = result.FareCategory,
            FarePolicyId = result.FarePolicyId,
            FareSlabId = result.FareSlabId,
            StationNames = result.StationNames
        };

        return Ok(response);
    }
}
