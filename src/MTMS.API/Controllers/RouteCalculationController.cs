
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/route-calculation")]
[Authorize(Roles = "Admin,Operator")]
public class RouteCalculationController : ControllerBase
{
    private readonly IRouteCalculationService _routeCalculationService;

    public RouteCalculationController(
        IRouteCalculationService routeCalculationService)
    {
        _routeCalculationService = routeCalculationService;
    }

    [HttpPost("shortest-route")]
    [ProducesResponseType(
        typeof(RouteCalculationResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CalculateShortestRoute(
        [FromBody] RouteCalculationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.OriginStationId <= 0 ||
            request.DestinationStationId <= 0)
        {
            return BadRequest(new
            {
                message = "Valid origin and destination station IDs must be provided."
            });
        }

        if (request.OriginStationId == request.DestinationStationId)
        {
            return BadRequest(new
            {
                message = "Origin and destination stations must be different."
            });
        }

        var result = await _routeCalculationService
            .CalculateShortestRouteAsync(
                request.OriginStationId,
                request.DestinationStationId,
                cancellationToken);

        if (result == null)
        {
            return NotFound(new
            {
                message = "No route found. Please check the stations and their connectivity."
            });
        }

        var response = new RouteCalculationResponse
        {
            OriginStationId = result.OriginStationId,
            DestinationStationId = result.DestinationStationId,
            TotalDistanceKm = result.TotalDistanceKm,
            StationIds = result.StationIds,
            StationNames = result.StationNames
        };

        return Ok(response);
    }
}
