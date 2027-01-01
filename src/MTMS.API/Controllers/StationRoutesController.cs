
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/station-routes")]
[Authorize(Roles = "Admin,Operator")]
public class StationRoutesController : ControllerBase
{
    private readonly IStationRouteService _stationRouteService;

    public StationRoutesController(
        IStationRouteService stationRouteService)
    {
        _stationRouteService = stationRouteService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(List<StationRouteResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllRoutes(
        CancellationToken cancellationToken)
    {
        var routes = await _stationRouteService.GetAllRoutesAsync(
            cancellationToken);

        var response = routes.Select(MapToResponse).ToList();

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(
        typeof(StationRouteResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRouteById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid route ID must be provided."
            });
        }

        var route = await _stationRouteService.GetRouteByIdAsync(
            id,
            cancellationToken);

        if (route == null)
        {
            return NotFound(new
            {
                message = "Route not found."
            });
        }

        return Ok(MapToResponse(route));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(
        typeof(StationRouteResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRoute(
        [FromBody] CreateStationRouteRequest request,
        CancellationToken cancellationToken)
    {
        var route = new StationRoute
        {
            FromStationId = request.FromStationId,
            ToStationId = request.ToStationId,
            DistanceKm = request.DistanceKm,
            IsActive = true
        };

        try
        {
            await _stationRouteService.AddRouteAsync(
                route,
                cancellationToken);

            var createdRoute =
                await _stationRouteService.GetRouteByIdAsync(
                    route.Id,
                    cancellationToken);

            if (createdRoute == null)
            {
                return Problem(
                    detail: "The route was created but could not be retrieved.",
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            return CreatedAtAction(
                nameof(GetRouteById),
                new { version = "1.0", id = route.Id },
                MapToResponse(createdRoute));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRoute(
        int id,
        [FromBody] UpdateStationRouteRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid route ID must be provided."
            });
        }

        var route = new StationRoute
        {
            Id = id,
            FromStationId = request.FromStationId,
            ToStationId = request.ToStationId,
            DistanceKm = request.DistanceKm,
            IsActive = request.IsActive
        };

        try
        {
            await _stationRouteService.UpdateRouteAsync(
                route,
                cancellationToken);

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateRoute(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "A valid route ID must be provided."
            });
        }

        try
        {
            await _stationRouteService.DeactivateRouteAsync(
                id,
                cancellationToken);

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static StationRouteResponse MapToResponse(
        StationRoute route)
    {
        return new StationRouteResponse
        {
            Id = route.Id,

            FromStationId = route.FromStationId,
            FromStationCode = route.FromStation?.StationCode ?? string.Empty,
            FromStationName = route.FromStation?.StationName ?? string.Empty,

            ToStationId = route.ToStationId,
            ToStationCode = route.ToStation?.StationCode ?? string.Empty,
            ToStationName = route.ToStation?.StationName ?? string.Empty,

            DistanceKm = route.DistanceKm,
            IsActive = route.IsActive
        };
    }
}
