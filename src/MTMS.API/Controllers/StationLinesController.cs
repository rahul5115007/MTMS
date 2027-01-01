
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/station-lines")]
[Authorize(Roles = "Admin,Operator")]
public class StationLinesController : ControllerBase
{
    private readonly IStationLineService _stationLineService;

    public StationLinesController(
        IStationLineService stationLineService)
    {
        _stationLineService = stationLineService;
    }

    // GET: api/v1/station-lines
    [HttpGet]
    public async Task<ActionResult<List<StationLineResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var stations = await _stationLineService
            .GetAllStationsWithLinesAsync(cancellationToken);

        return Ok(stations.Select(MapStation).ToList());
    }

    // GET: api/v1/station-lines/station/1
    [HttpGet("station/{stationId:int}")]
    public async Task<ActionResult<StationLineResponse>> GetByStation(
        int stationId,
        CancellationToken cancellationToken)
    {
        if (stationId <= 0)
            return BadRequest(new { message = "Invalid station ID." });

        var station = await _stationLineService
            .GetStationWithLinesAsync(stationId, cancellationToken);

        if (station == null)
            return NotFound(new { message = "Station not found." });

        return Ok(MapStation(station));
    }

    // PUT: api/v1/station-lines/station/1
    [HttpPut("station/{stationId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignLines(
        int stationId,
        [FromBody] AssignStationLinesRequest request,
        CancellationToken cancellationToken)
    {
        if (stationId <= 0)
            return BadRequest(new { message = "Invalid station ID." });

        try
        {
            await _stationLineService.AssignLinesToStationAsync(
                stationId,
                request.MetroLineIds,
                cancellationToken);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Station not found or inactive."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return NoContent();
    }

    // GET: api/v1/station-lines/line/1
    [HttpGet("line/{metroLineId:int}")]
    public async Task<ActionResult<List<StationLineResponse>>> GetByLine(
        int metroLineId,
        CancellationToken cancellationToken)
    {
        if (metroLineId <= 0)
            return BadRequest(new { message = "Invalid metro line ID." });

        var stations = await _stationLineService
            .GetStationsByLineAsync(metroLineId, cancellationToken);

        return Ok(stations.Select(MapStationWithoutLines).ToList());
    }

    // GET: api/v1/station-lines/interchanges
    [HttpGet("interchanges")]
    public async Task<ActionResult<List<StationLineResponse>>> GetInterchanges(
        CancellationToken cancellationToken)
    {
        var stations = await _stationLineService
            .GetInterchangeStationsAsync(cancellationToken);

        return Ok(stations.Select(MapStation).ToList());
    }

    private static StationLineResponse MapStation(
        MTMS.Domain.Entities.Station station)
    {
        return new StationLineResponse
        {
            StationId = station.Id,
            StationCode = station.StationCode,
            StationName = station.StationName,
            IsActive = station.IsActive,
            MetroLines = station.StationLines
                .Where(sl => sl.MetroLine.IsActive)
                .Select(sl => new MetroLineResponse
                {
                    Id = sl.MetroLine.Id,
                    LineCode = sl.MetroLine.LineCode,
                    LineName = sl.MetroLine.LineName,
                    IsActive = sl.MetroLine.IsActive
                })
                .ToList()
        };
    }

    private static StationLineResponse MapStationWithoutLines(
        MTMS.Domain.Entities.Station station)
    {
        return new StationLineResponse
        {
            StationId = station.Id,
            StationCode = station.StationCode,
            StationName = station.StationName,
            IsActive = station.IsActive
        };
    }
}
