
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
    public async Task<ActionResult<List<StationLineResponse>>> GetAll()
    {
        var stations = await _stationLineService
            .GetAllStationsWithLinesAsync();

        return Ok(stations.Select(MapStation).ToList());
    }

    // GET: api/v1/station-lines/station/1
    [HttpGet("station/{stationId:int}")]
    public async Task<ActionResult<StationLineResponse>> GetByStation(
        int stationId)
    {
        var station = await _stationLineService
            .GetStationWithLinesAsync(stationId);

        if (station == null)
            return NotFound(new { message = "Station not found." });

        return Ok(MapStation(station));
    }

    // PUT: api/v1/station-lines/station/1
    [HttpPut("station/{stationId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignLines(
        int stationId,
        [FromBody] AssignStationLinesRequest request)
    {
        try
        {
            await _stationLineService.AssignLinesToStationAsync(
                stationId,
                request.MetroLineIds);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return NoContent();
    }

    // GET: api/v1/station-lines/line/1
    [HttpGet("line/{metroLineId:int}")]
    public async Task<ActionResult<List<StationLineResponse>>> GetByLine(
        int metroLineId)
    {
        var stations = await _stationLineService
            .GetStationsByLineAsync(metroLineId);

        return Ok(stations.Select(MapStationWithoutLines).ToList());
    }

    // GET: api/v1/station-lines/interchanges
    [HttpGet("interchanges")]
    public async Task<ActionResult<List<StationLineResponse>>> GetInterchanges()
    {
        var stations = await _stationLineService
            .GetInterchangeStationsAsync();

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
