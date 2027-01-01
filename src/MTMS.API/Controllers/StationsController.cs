
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/stations")]
[Authorize(Roles = "Admin,Operator")]
public class StationsController : ControllerBase
{
    private readonly IStationService _stationService;

    public StationsController(IStationService stationService)
    {
        _stationService = stationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllStations(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (search?.Length > 100)
        {
            return BadRequest(new
            {
                message = "Search term cannot exceed 100 characters."
            });
        }

        var stations = string.IsNullOrWhiteSpace(search)
            ? await _stationService.GetAllStationsAsync(cancellationToken)
            : await _stationService.SearchStationsAsync(
                search.Trim(),
                cancellationToken);

        return Ok(stations.Select(ToResponse).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetStationById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Station ID must be greater than zero."
            });
        }

        var station = await _stationService.GetStationByIdAsync(
            id,
            cancellationToken);

        if (station == null)
        {
            return NotFound(new
            {
                message = "Station not found."
            });
        }

        return Ok(ToResponse(station));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateStation(
        [FromBody] CreateStationRequest request,
        CancellationToken cancellationToken)
    {
        var station = new Station
        {
            StationCode = request.StationCode,
            StationName = request.StationName,
            IsActive = true
        };

        try
        {
            await _stationService.AddStationAsync(
                station,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException)
        {
            return Conflict(new
            {
                message = "This station code already exists."
            });
        }

        return CreatedAtAction(
            nameof(GetStationById),
            new { version = "1.0", id = station.Id },
            ToResponse(station));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStation(
        int id,
        [FromBody] UpdateStationRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Station ID must be greater than zero."
            });
        }

        var station = new Station
        {
            Id = id,
            StationCode = request.StationCode,
            StationName = request.StationName,
            IsActive = request.IsActive
        };

        try
        {
            await _stationService.UpdateStationAsync(
                station,
                cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Station not found."
            });
        }
        catch (InvalidOperationException)
        {
            return Conflict(new
            {
                message = "This station code already exists."
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateStation(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Station ID must be greater than zero."
            });
        }

        try
        {
            await _stationService.DeactivateStationAsync(
                id,
                cancellationToken);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Station not found."
            });
        }

        return NoContent();
    }

    private static StationResponse ToResponse(Station station)
    {
        return new StationResponse
        {
            Id = station.Id,
            StationCode = station.StationCode,
            StationName = station.StationName,
            IsActive = station.IsActive
        };
    }
}
