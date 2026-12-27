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

    // GET: api/v1/stations
    // GET: api/v1/stations?search=Rajiv

    [HttpGet]
    public async Task<IActionResult> GetAllStations(
        [FromQuery] string? search)
    {
        var stations = string.IsNullOrWhiteSpace(search)
            ? await _stationService.GetAllStationsAsync()
            : await _stationService.SearchStationsAsync(search.Trim());

        var response = stations.Select(ToResponse).ToList();

        return Ok(response);
    }

    // GET: api/v1/stations/1

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetStationById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Station ID must be greater than zero."
            });
        }

        var station = await _stationService.GetStationByIdAsync(id);

        if (station == null)
        {
            return NotFound(new
            {
                message = "Station not found."
            });
        }

        return Ok(ToResponse(station));
    }

    // POST: api/v1/stations

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateStation(
        [FromBody] CreateStationRequest request)
    {
        var station = new Station
        {
            StationCode = request.StationCode,
            StationName = request.StationName,
            IsActive = true
        };

        try
        {
            await _stationService.AddStationAsync(station);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }

        return CreatedAtAction(
            nameof(GetStationById),
            new
            {
                version = "1.0",
                id = station.Id
            },
            ToResponse(station));
    }

    // PUT: api/v1/stations/1

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStation(
        int id,
        [FromBody] UpdateStationRequest request)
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
            await _stationService.UpdateStationAsync(station);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Station not found."
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }

        return NoContent();
    }

    // DELETE: api/v1/stations/1
    // Performs soft deactivation.

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateStation(int id)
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
            await _stationService.DeactivateStationAsync(id);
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