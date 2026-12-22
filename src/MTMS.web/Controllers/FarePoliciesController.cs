
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class FarePoliciesController : Controller
{
    private readonly IFarePolicyService _farePolicyService;

    public FarePoliciesController(
        IFarePolicyService farePolicyService)
    {
        _farePolicyService = farePolicyService;
    }

    public async Task<IActionResult> Index()
    {
        var policies =
            await _farePolicyService.GetAllPoliciesAsync();

        return View(policies);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FarePolicy policy)
    {
        if (!ModelState.IsValid)
            return View(policy);

        try
        {
            await _farePolicyService.AddPolicyAsync(policy);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(policy);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var policy =
            await _farePolicyService.GetPolicyByIdAsync(id);

        if (policy == null)
            return NotFound();

        return View(policy);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FarePolicy policy)
    {
        if (!ModelState.IsValid)
            return View(policy);

        try
        {
            await _farePolicyService.UpdatePolicyAsync(policy);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(policy);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _farePolicyService.DeactivatePolicyAsync(id);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}
