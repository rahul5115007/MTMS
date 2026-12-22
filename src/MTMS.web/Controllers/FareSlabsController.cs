
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MTMS.Application.Interfaces;
using MTMS.Domain.Entities;

namespace MTMS.Web.Controllers;

[Authorize(Roles = "Admin")]
public class FareSlabsController : Controller
{
    private readonly IFareSlabService _fareSlabService;
    private readonly IFarePolicyService _farePolicyService;

    public FareSlabsController(
        IFareSlabService fareSlabService,
        IFarePolicyService farePolicyService)
    {
        _fareSlabService = fareSlabService;
        _farePolicyService = farePolicyService;
    }

    public async Task<IActionResult> Index(int policyId)
    {
        var policy = await _farePolicyService.GetPolicyByIdAsync(policyId);

        if (policy == null)
            return NotFound();

        ViewBag.PolicyName = policy.PolicyName;
        ViewBag.PolicyId = policy.Id;

        var slabs = await _fareSlabService
            .GetSlabsByPolicyAsync(policyId);

        return View(slabs);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int policyId)
    {
        var policy = await _farePolicyService.GetPolicyByIdAsync(policyId);

        if (policy == null)
            return NotFound();

        ViewBag.PolicyName = policy.PolicyName;

        return View(new FareSlab
        {
            FarePolicyId = policyId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FareSlab slab)
    {
        try
        {
            await _fareSlabService.AddSlabAsync(slab);

            return RedirectToAction(
                nameof(Index),
                new { policyId = slab.FarePolicyId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            var policy = await _farePolicyService
                .GetPolicyByIdAsync(slab.FarePolicyId);

            if (policy == null)
                return NotFound();

            ViewBag.PolicyName = policy.PolicyName;

            return View(slab);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var slab = await _fareSlabService.GetSlabByIdAsync(id);

        if (slab == null)
            return NotFound();

        var policy = await _farePolicyService
            .GetPolicyByIdAsync(slab.FarePolicyId);

        if (policy == null)
            return NotFound();

        ViewBag.PolicyName = policy.PolicyName;

        return View(slab);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FareSlab slab)
    {
        try
        {
            await _fareSlabService.UpdateSlabAsync(slab);

            return RedirectToAction(
                nameof(Index),
                new { policyId = slab.FarePolicyId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            var policy = await _farePolicyService
                .GetPolicyByIdAsync(slab.FarePolicyId);

            if (policy == null)
                return NotFound();

            ViewBag.PolicyName = policy.PolicyName;

            return View(slab);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int policyId)
    {
        await _fareSlabService.DeleteSlabAsync(id);

        return RedirectToAction(
            nameof(Index),
            new { policyId });
    }
}
