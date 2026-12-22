using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class MetroLinesController : Controller
{
    private readonly IMetroLineService _metroLineService;

    public MetroLinesController(IMetroLineService metroLineService)
    {
        _metroLineService = metroLineService;
    }

    public async Task<IActionResult> Index(string? searchTerm)
    {
        var lines = string.IsNullOrWhiteSpace(searchTerm)
            ? await _metroLineService.GetAllLinesAsync()
            : await _metroLineService.SearchLinesAsync(searchTerm.Trim());

        ViewBag.SearchTerm = searchTerm;

        return View(lines);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MetroLine metroLine)
    {
        if (!ModelState.IsValid)
            return View(metroLine);

        try
        {
            await _metroLineService.AddLineAsync(metroLine);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(metroLine.LineCode), ex.Message);
            return View(metroLine);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var line = await _metroLineService.GetLineByIdAsync(id);

        if (line == null)
            return NotFound();

        return View(line);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MetroLine metroLine)
    {
        if (id != metroLine.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(metroLine);

        try
        {
            await _metroLineService.UpdateLineAsync(metroLine);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(metroLine.LineCode), ex.Message);
            return View(metroLine);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _metroLineService.DeactivateLineAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
