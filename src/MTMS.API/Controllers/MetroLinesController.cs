using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.API.DTOs;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.API.Controllers;

[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/metro-lines")]
[Authorize(Roles = "Admin,Operator")]
public class MetroLinesController : ControllerBase
{
    private readonly IMetroLineService _metroLineService;

    public MetroLinesController(IMetroLineService metroLineService)
    {
        _metroLineService = metroLineService;
    }

    // GET: api/v1/metro-lines
    [HttpGet]
    public async Task<ActionResult<List<MetroLineResponse>>> GetAll(
        [FromQuery] string? search = null)
    {
        var lines = string.IsNullOrWhiteSpace(search)
            ? await _metroLineService.GetAllLinesAsync()
            : await _metroLineService.SearchLinesAsync(search);

        var response = lines.Select(line => new MetroLineResponse
        {
            Id = line.Id,
            LineCode = line.LineCode,
            LineName = line.LineName,
            IsActive = line.IsActive
        }).ToList();

        return Ok(response);
    }

    // GET: api/v1/metro-lines/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MetroLineResponse>> GetById(int id)
    {
        var line = await _metroLineService.GetLineByIdAsync(id);

        if (line == null)
            return NotFound(new { message = "Metro line not found." });

        return Ok(new MetroLineResponse
        {
            Id = line.Id,
            LineCode = line.LineCode,
            LineName = line.LineName,
            IsActive = line.IsActive
        });
    }

    // POST: api/v1/metro-lines
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MetroLineResponse>> Create(
        [FromBody] CreateMetroLineRequest request)
    {
        var line = new MetroLine
        {
            LineCode = request.LineCode,
            LineName = request.LineName,
            IsActive = true
        };

        try
        {
            await _metroLineService.AddLineAsync(line);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var response = new MetroLineResponse
        {
            Id = line.Id,
            LineCode = line.LineCode,
            LineName = line.LineName,
            IsActive = line.IsActive
        };

        return CreatedAtAction(
            nameof(GetById),
            new { version = "1.0", id = line.Id },
            response);
    }

    // PUT: api/v1/metro-lines/1
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MetroLineResponse>> Update(
        int id,
        [FromBody] UpdateMetroLineRequest request)
    {
        var line = new MetroLine
        {
            Id = id,
            LineCode = request.LineCode,
            LineName = request.LineName,
            IsActive = request.IsActive
        };

        try
        {
            await _metroLineService.UpdateLineAsync(line);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Metro line not found." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return Ok(new MetroLineResponse
        {
            Id = line.Id,
            LineCode = line.LineCode.Trim().ToUpperInvariant(),
            LineName = line.LineName.Trim(),
            IsActive = line.IsActive
        });
    }

    // DELETE: api/v1/metro-lines/1
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _metroLineService.DeactivateLineAsync(id);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Metro line not found." });
        }

        return NoContent();
    }
}